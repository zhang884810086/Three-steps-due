using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace SanBuQi.Infrastructure
{
    public sealed class AtomicJsonStore
    {
        private sealed class Envelope
        {
            public int version = 1;
            public string payload;
            public string checksum;
        }
        private readonly string root;
        public string Notice { get; private set; } = "";
        public AtomicJsonStore(string root) { this.root = Path.GetFullPath(root); }
        public bool Exists(string name) => File.Exists(PathFor(name)) || File.Exists(PathFor(name) + ".bak");
        public void Delete(string name)
        {
            string path = PathFor(name);
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }

        public T Load<T>(string name, Action<T> validate)
        {
            string path = PathFor(name);
            Notice = "";
            try { return Read(path, validate); }
            catch (Exception error) when (Recoverable(error))
            {
                if (!File.Exists(path + ".bak")) throw new InvalidDataException("无法读取 " + name + "，原文件已保留。", error);
                T restored = Read(path + ".bak", validate);
                Notice = "主文件不可用，已读取上一份备份。";
                return restored;
            }
        }

        public void Save<T>(string name, T value, Action<T> validate)
        {
            validate(value);
            Directory.CreateDirectory(root);
            string path = PathFor(name);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                try
                {
                    string payload = JsonConvert.SerializeObject(value);
                    var envelope = new Envelope { payload = payload, checksum = Hash(payload) };
                    byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(envelope));
                    using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                    Read(temporary, validate);
                    if (File.Exists(path))
                    {
                        bool valid = true;
                        try { Read(path, validate); }
                        catch (Exception error) when (Recoverable(error)) { valid = false; }
                        if (!valid) File.Copy(path, path + ".corrupt-" + Guid.NewGuid().ToString("N"));
                        File.Replace(temporary, path, valid ? path + ".bak" : null);
                    }
                    else File.Move(temporary, path);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
        }

        private static T Read<T>(string path, Action<T> validate)
        {
            try
            {
                var envelope = JsonConvert.DeserializeObject<Envelope>(File.ReadAllText(path));
                if (envelope == null || envelope.version != 1 || envelope.payload == null || envelope.checksum != Hash(envelope.payload))
                    throw new InvalidDataException("文件校验失败或格式不兼容。");
                T value = JsonConvert.DeserializeObject<T>(envelope.payload);
                if (value == null) throw new InvalidDataException("文件内容为空。");
                validate(value);
                return value;
            }
            catch (JsonException error) { throw new InvalidDataException("文件内容无法解析。", error); }
        }

        private string PathFor(string name)
        {
            if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("存储名称无效。");
            return Path.Combine(root, name);
        }
        private static bool Recoverable(Exception error) => error is InvalidDataException || error is IOException || error is ArgumentException ||
            error is UnauthorizedAccessException || error is InvalidOperationException;
        private static string Hash(string payload)
        {
            using (SHA256 hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "");
        }
    }
}
