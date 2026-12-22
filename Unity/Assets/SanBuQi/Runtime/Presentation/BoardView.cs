using System;
using System.Collections;
using System.Collections.Generic;
using SanBuQi.Application;
using SanBuQi.Core;
using UnityEngine;

namespace SanBuQi.Presentation
{
    // 只负责把状态画出来。能不能结清、会不会被推，都问 Core。
    public sealed class BoardView : MonoBehaviour
    {
        private static readonly Color LightColor = new Color(1f, .80f, .38f);
        private static readonly Color CornerColor = new Color(.36f, .76f, .70f, .85f);
        private static readonly Color DebtColor = new Color(1f, .70f, .30f);
        private static readonly Color ArrowInk = new Color(.12f, .08f, .05f);

        private sealed class LightMarker
        {
            public Transform root;
            public float born;
            public float phase;
        }

        private readonly Dictionary<Cell, LightMarker> lights = new Dictionary<Cell, LightMarker>();
        private readonly List<GameObject> corners = new List<GameObject>();
        private Transform root;
        private Transform player;
        private SpriteRenderer body;
        private Sprite detail, crest;
        private float diameter;
        private SpriteRenderer[] facets;
        private float lastPickup = -10;
        internal Vector3 PieceCenter => body.transform.position;
        internal float PieceDiameter => diameter;
        private Material boardMaterial;
        private float actorShown = 1f;
        private SpriteRenderer plate, rim;
        private PieceTrail trail;
        private Color pickupTint = LightColor;
        private SpriteRenderer pushArrow;
        private SpriteRenderer pushOutline;
        private SpriteRenderer settleMark;
        private bool canSettle;
        private bool LargeBoard => width >= 15 && height >= 15;
        private Sprite boardSprite;
        private Texture2D boardTexture;
        private int width;
        private int height;
        private string[] paintedRows;
        private Cell[] paintedCorners;

        private Coroutine intro;
        public bool Introducing { get; private set; }

        private Vector3 focusPoint;
        public Vector3 PlayerPosition
        {
            get => player.localPosition;
            set
            {
                if (LargeBoard && player.localPosition != value) settleMark.enabled = false;
                trail?.Move(player.localPosition, value);
                focusPoint = player.localPosition = value;
            }
        }
        public Vector3 World(Cell cell) => new Vector3(cell.x, height + 1 - cell.y, 0);

        // 朝墙冲到接触面，压扁，墙面上留一颗亮斑，再弹回原来的格子。
        public IEnumerator Bump(Cell stay, Cell into, float speed, Func<bool> paused)
        {
            if (speed < 1f) speed = 1f;
            Vector3 home = World(stay);
            Vector3 wall = World(into);
            Vector3 lunge = Vector3.Lerp(home, wall, .4f);
            Vector3 face = Vector3.Lerp(home, wall, .5f);
            Vector3 delta = wall - home;
            bool horizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            Vector3 resting = player.localScale;
            Vector3 squashed = new Vector3(
                resting.x * (horizontal ? .72f : 1.18f),
                resting.y * (horizontal ? 1.18f : .72f),
                resting.z);
            SpriteRenderer spark = Draw("Impact", root, Shapes.Glow, new Color(1f, .97f, .9f, 0f), 18);
            spark.transform.localPosition = face;
            spark.transform.localScale = Vector3.one * .16f;

            float lungeTime = .07f / speed;
            float elapsed = 0f;
            while (elapsed < lungeTime)
            {
                if (paused != null && paused()) { yield return null; continue; }
                elapsed += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / lungeTime), 2f);
                player.localPosition = Vector3.Lerp(home, lunge, k);
                player.localScale = Vector3.Lerp(resting, squashed, k);
                spark.color = new Color(1f, .97f, .9f, k);
                spark.transform.localScale = Vector3.one * Mathf.Lerp(.16f, .62f, k);
                yield return null;
            }
            player.localPosition = lunge;
            player.localScale = squashed;

            float backTime = .16f / speed;
            elapsed = 0f;
            while (elapsed < backTime)
            {
                if (paused != null && paused()) { yield return null; continue; }
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / backTime);
                float along = 1f - EaseOutBack(u);
                player.localPosition = home + (lunge - home) * along;
                player.localScale = Vector3.LerpUnclamped(resting, squashed, Mathf.Clamp(along, -.2f, 1f));
                float fade = 1f - Motion.Ease(u);
                spark.color = Color.Lerp(new Color(1f, .70f, .30f, fade), new Color(1f, .96f, .84f, fade), u);
                spark.transform.localScale = Vector3.one * Mathf.Lerp(.62f, .2f, Motion.Ease(u));
                yield return null;
            }
            player.localPosition = home;
            player.localScale = resting;
            Destroy(spark.gameObject);
        }

        private static float EaseOutBack(float t)
        {
            const float overshoot = .7f;
            float p = t - 1f;
            return 1f + (overshoot + 1f) * p * p * p + overshoot * p * p;
        }

        public void Initialize(GameState state, PieceAppearance appearance = PieceAppearance.Default)
        {
            width = state.map.Width; height = state.map.Height;
            root = new GameObject("Root").transform;
            root.SetParent(transform, false);

            // 一张带金属框的石板。人和光叠在上面。
            RoomColors look = MapLook.For(state.map.id);
            Vector3 center = new Vector3((width + 1) * .5f, (height + 1) * .5f, 0);
            boardSprite = BoardSurface.Build(state.map, out boardTexture);
            plate = Draw("Plate", root, boardSprite, Color.white, 0);
            plate.transform.localPosition = center;
            boardMaterial = BoardSurface.CreateMaterial(state.map, look, boardTexture);
            if (boardMaterial != null) plate.sharedMaterial = boardMaterial;

            // 装饰边框只适用于现有的 21×21 棋盘。教学和自定义尺寸保留着色器原框。
            if (width == 21 && height == 21)
            {
                var art = MoonArt.Picture("Rim.png");
                if (art != null)
                {
                    rim = Draw("JadeFrame", root, art, Color.clear, 1);
                    rim.transform.localPosition = center;
                    rim.transform.localScale = Vector3.one * ((width + 2 + 2 * BoardSurface.Lip) / art.bounds.size.x);
                }
            }
            settleMark = Draw("SettleHere", root, LargeBoard ? Shapes.Brackets : Shapes.Frame, DebtColor, 6);
            player = new GameObject("Player").transform;
            player.SetParent(root, false);
            SpriteRenderer contact = Draw("Contact", player, Shapes.Glow, new Color(0, 0, 0, .5f), 7);
            contact.transform.localScale = new Vector3(.9f, .36f, 1);
            contact.transform.localPosition = new Vector3(.04f, -.18f, 0);
            var lookPiece = PieceLooks.Resolve(appearance);
            bool ornate = PieceLooks.Tier(appearance) > 0;
            if (ornate)
            {
                trail = new PieceTrail(root, appearance);
                pickupTint = PieceLooks.Accent(appearance);
                facets = new SpriteRenderer[PieceLooks.Tier(appearance) + 1];
                for (int i = 0; i < facets.Length; i++)
                    facets[i] = Draw("Facet", player, Shapes.Glint, Color.clear, 13);
            }
            bool large = LargeBoard;
            if (lookPiece.Textured)
            {
                Color glow = ornate ? pickupTint : new Color(.56f, 1f, .87f);
                glow.a = ornate ? .95f : .5f;
                Draw("Aura", player, Shapes.Glow, glow, 8).transform.localScale = Vector3.one * (ornate ? 2.45f : 1.95f);
                Draw("Edge", player, Shapes.Disc, new Color(.018f, .036f, .064f), 9).transform.localScale = Vector3.one * (large ? (ornate ? 1.72f : 1.64f) : 1.01f);
                Color rimTint = ornate && large ? Color.white : PieceLooks.BoardRim(appearance);
                Draw("Highlight", player, large ? PieceLooks.Bezel(appearance) : Shapes.Ring, rimTint, 10).transform.localScale =
                    Vector3.one * (large ? (ornate ? 1.60f : 1.53f) : 1.17f);
            }
            else
            {
                Color color = lookPiece.Tint;
                Draw("Glow", player, Shapes.Glow, new Color(color.r, color.g, color.b, .5f), 8)
                    .transform.localScale = Vector3.one * 2.2f;
                Draw("Ring", player, Shapes.Ring, new Color(1f, 1f, 1f, .4f), 9).transform.localScale = Vector3.one * .78f;
                SpriteRenderer shine = Draw("Shine", player, Shapes.Disc, new Color(1f, 1f, 1f, .7f), 11);
                shine.transform.localScale = Vector3.one * .16f;
                shine.transform.localPosition = new Vector3(-.1f, .12f, 0);
            }
            Vector3 size = lookPiece.Sprite.bounds.size;
            diameter = large ? PieceLooks.BoardDiameter(appearance) : (ornate ? .94f : .76f);
            detail = lookPiece.Sprite;
            crest = ornate ? PieceLooks.Resolve(appearance, compact: true).Sprite : detail;
            body = Draw("Body", player, detail, lookPiece.Tint, 11);
            body.transform.localScale = Vector3.one * (diameter / Mathf.Max(size.x, size.y));
            Sprite direction = large ? Shapes.Pointer : Shapes.Arrow;
            pushOutline = Draw("NextPushEdge", player, large ? Shapes.PointerBorder : direction, ArrowInk, 18);
            pushOutline.transform.localScale = Vector3.one * (large ? .54f : .64f);
            pushArrow = Draw("NextPush", player, direction, DebtColor, 19);
            pushArrow.transform.localScale = Vector3.one * (large ? .54f : .5f);
            Sync(state, false);
            Introducing = true;
            actorShown = 0f;
            player.localScale = Vector3.zero;
            intro = StartCoroutine(PlayIntro(UnityEngine.Random.value < .5f));
        }

        // 整张图按真实时间连续扫过。切成条再弹会有接缝，也会在换回整图时跳一下。
        private IEnumerator PlayIntro(bool reveal)
        {
            if (boardMaterial != null)
            {
                boardMaterial.SetFloat("_Mode", reveal ? 0f : 1f);
                boardMaterial.SetFloat("_Progress", 0f);
            }
            yield return null;
            float start = Time.unscaledTime;
            float duration = reveal ? .9f : 1.05f;
            while (Time.unscaledTime - start < duration)
            {
                float eased = Motion.Ease((Time.unscaledTime - start) / duration);
                if (boardMaterial != null) boardMaterial.SetFloat("_Progress", eased);
                float appear = Motion.Ease(Mathf.InverseLerp(.58f, 1f, eased));
                actorShown = appear;
                player.localScale = Vector3.one * appear;
                yield return null;
            }
            FinishIntro();
        }

        public void SkipIntro()
        {
            if (!Introducing) return;
            if (intro != null) StopCoroutine(intro);
            FinishIntro();
        }

        // 停掉走子、撞墙和入场，直接画到这一步的终态。
        public void CutTo(GameState state)
        {
            SkipIntro();
            StopAllCoroutines();
            trail?.Clear();
            if (root != null)
            {
                for (int i = root.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.GetChild(i);
                    if (child.name == "Impact" || child.name == "Collected") Destroy(child.gameObject);
                }
                root.localPosition = Vector3.zero;
            }
            if (player != null) player.localScale = Vector3.one;
            if (state != null) Sync(state, false);
        }

        private void FinishIntro()
        {
            intro = null;
            if (boardMaterial != null) boardMaterial.SetFloat("_Progress", 1f);
            actorShown = 1f;
            player.localScale = Vector3.one;
            Introducing = false;
        }

        public void Sync(GameState state) => Sync(state, true);

        private void Sync(GameState state, bool animate)
        {
            var stale = new List<Cell>();
            foreach (Cell cell in lights.Keys) if (!state.lights.Contains(cell)) stale.Add(cell);
            foreach (Cell cell in stale) RemoveLight(cell);
            foreach (Cell cell in state.lights) AddLight(cell, animate);

            if (!SameCorners(state.corners))
            {
                foreach (GameObject marker in corners) Destroy(marker);
                corners.Clear();
                foreach (Cell cell in state.corners)
                {
                    SpriteRenderer marker = Draw("Corner", root, Shapes.Frame, CornerColor, 5);
                    marker.transform.localPosition = World(cell);
                    corners.Add(marker.gameObject);
                }
                paintedCorners = state.corners.ToArray();
            }

            if (boardTexture != null && !SameMap(state.map))
            {
                BoardSurface.WriteCells(boardTexture, state.map);
                paintedRows = (string[])state.map.rows.Clone();
            }
            focusPoint = player.localPosition = World(state.position);
            canSettle = GameEngine.CanSettle(state);
            settleMark.enabled = canSettle || LargeBoard && state.corners.Contains(state.position);
            settleMark.transform.localPosition = World(state.position);
            UpdateHints(state);

            // 方向记录满时，在人旁边标出下次拐弯会被推向哪边。
            bool armed = !state.dead && state.queue.Count == state.limit;
            pushArrow.enabled = armed;
            pushOutline.enabled = armed;
            if (!armed) return;
            Vector3 push = World(GameEngine.Offset(state.position, GameEngine.Opposite(state.queue[0]))) - World(state.position);
            // 箭头尖端留在相邻格中心之前，避免遮住紧挨棋子的光点。
            Vector3 at = push * (LargeBoard ? .628f : .70f);
            Quaternion turn = Quaternion.Euler(0, 0, Mathf.Atan2(push.y, push.x) * Mathf.Rad2Deg - 90);
            pushArrow.transform.localPosition = at;
            pushOutline.transform.localPosition = at;
            pushArrow.transform.localRotation = turn;
            pushOutline.transform.localRotation = turn;
        }

        private bool SameCorners(List<Cell> cells)
        {
            if (paintedCorners == null || paintedCorners.Length != cells.Count) return false;
            for (int i = 0; i < cells.Count; i++)
                if (paintedCorners[i] != cells[i]) return false;
            return true;
        }

        private bool SameMap(MapDefinition map)
        {
            if (paintedRows == null || map.rows == null || paintedRows.Length != map.rows.Length) return false;
            for (int i = 0; i < paintedRows.Length; i++)
                if (!string.Equals(paintedRows[i], map.rows[i], StringComparison.Ordinal)) return false;
            return true;
        }

        private void UpdateHints(GameState state)
        {
            if (boardMaterial == null) return;
            bool show = !state.dead && state.queue.Count > 0;
            boardMaterial.SetFloat("_HintShow", show ? 1f : 0f);
            if (show) boardMaterial.SetFloat("_HintDir", (float)GameEngine.Opposite(state.queue[0]));
        }

        public void AddLight(Cell cell) => AddLight(cell, true);

        private void AddLight(Cell cell, bool animate)
        {
            if (lights.ContainsKey(cell)) return;
            Transform marker = new GameObject("Light").transform;
            marker.SetParent(root, false);
            marker.localPosition = World(cell);
            Draw("Halo", marker, Shapes.Glow, new Color(LightColor.r, LightColor.g, LightColor.b, .28f), 13)
                .transform.localScale = Vector3.one * 2.5f;
            Draw("Glow", marker, Shapes.Glow, new Color(1f, .94f, .72f, .85f), 14)
                .transform.localScale = Vector3.one * 1.05f;
            Draw("Core", marker, Shapes.Disc, new Color(1f, .87f, .43f), 15).transform.localScale = Vector3.one * .32f;
            SpriteRenderer spark = Draw("Spark", marker, Shapes.Disc, new Color(1f, 1f, 1f, .85f), 16);
            spark.transform.localScale = Vector3.one * .13f;
            spark.transform.localPosition = new Vector3(-.04f, .05f, 0);
            lights.Add(cell, new LightMarker {
                root = marker, born = animate ? Time.unscaledTime : -1, phase = (cell.x * 7 + cell.y * 13) % 10
            });
        }

        public void RemoveLight(Cell cell)
        {
            if (!lights.TryGetValue(cell, out LightMarker marker)) return;
            Destroy(marker.root.gameObject);
            lights.Remove(cell);
        }

        public void Collect(Cell cell)
        {
            RemoveLight(cell);
            trail?.Burst(World(cell));
            lastPickup = Time.unscaledTime;
            StartCoroutine(Pop(World(cell)));
        }

        private IEnumerator Pop(Vector3 position)
        {
            SpriteRenderer ring = Draw("Collected", root, Shapes.Ring, pickupTint, 17);
            ring.transform.localPosition = position;
            for (float time = 0; time < .22f; time += Time.unscaledDeltaTime)
            {
                float progress = time / .22f;
                ring.transform.localScale = Vector3.one * Mathf.Lerp(.4f, 1.3f, progress);
                ring.color = new Color(pickupTint.r, pickupTint.g, pickupTint.b, 1 - progress);
                yield return null;
            }
            Destroy(ring.gameObject);
        }

        // 副窗留出足够空间显示方向标。放大模式抵达边界时改为靠边。
        internal Rect FocusRegion(int zoom)
        {
            float span = Mathf.Max(width, height) + 3.6f;
            float side = zoom == 1 ? 2.2f : span / zoom;
            // 边缘多留半格，确保棋子外圈、方向标与转向框不会被金边截断。
            float margin = zoom == 1 ? .5f : side * .5f - 1.8f / zoom - .58f;
            // 相机不要跟随撞墙回弹，否则棋子看起来会停在原地。
            Vector3 pos = focusPoint;
            float x = Mathf.Clamp(pos.x, .5f + margin, width + .5f - margin);
            float y = Mathf.Clamp(pos.y, .5f + margin, height + .5f - margin);
            return new Rect(x - side * .5f, y - side * .5f, side, side);
        }

        internal Rect NormalizedWindow(Rect region, int zoom)
        {
            float span = Mathf.Max(width, height) + 3.6f;
            float lip = 1.8f / zoom;
            Vector2 center = new Vector2((width + 1) * .5f, (height + 1) * .5f);
            Vector2 offset = (region.center - center) / span + Vector2.one * .5f;
            float size = (region.width - 2 * lip) / span;
            return new Rect(offset - Vector2.one * (.5f * size), Vector2.one * size);
        }

        // 撞墙时整块棋盘横向抖一下，相机保持不动。
        public void SetShake(float offset) => root.localPosition = new Vector3(offset, 0, 0);

        // 把相机对到界面留给棋盘的那块屏幕区域（像素），窗口怎么拉都完整显示。
        public void Frame(Rect area, bool miniMap = false)
        {
            Camera view = Camera.main;
            if (view == null || area.width < 1 || area.height < 1 || Screen.height < 1) return;
            float unitsPerPixel = Mathf.Max((width + 3.6f) / area.width, (height + 3.6f) / area.height);
            var sprite = miniMap ? crest : detail;
            if (body.sprite != sprite) body.sprite = sprite;
            Vector2 shift = (area.center - new Vector2(Screen.width, Screen.height) * .5f) * unitsPerPixel;
            view.orthographic = true;
            view.orthographicSize = unitsPerPixel * Screen.height * .5f;
            view.transform.position = new Vector3((width + 1) * .5f - shift.x, (height + 1) * .5f - shift.y, -10);
        }

        internal void RenderFocus(Camera lens)
        {
            // 只给定位小地图使用简化标记。主棋盘始终呈现装备的原画。
            var overview = body.sprite;
            if (overview == detail)
            {
                lens.Render();
                return;
            }
            body.sprite = detail;
            try { lens.Render(); }
            finally { body.sprite = overview; }
        }

        private void AnimateFacets(float now)
        {
            float burst = 1 - Mathf.Clamp01((now - lastPickup) / .55f);
            for (int i = 0; i < facets.Length; i++)
            {
                var star = facets[i];
                float phase = now * 2.8f + i * 4.3f;
                float light = Mathf.Pow(.5f + .5f * Mathf.Sin(phase), 3);
                float angle = 2.22f + 6.283f * i / facets.Length + now * .18f;
                star.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (.458f * diameter);
                star.transform.localRotation = Quaternion.Euler(0, 0, phase * 16);
                star.transform.localScale = Vector3.one * (diameter * (.09f + .18f * light + .22f * burst));
                Color tint = Color.Lerp(pickupTint, Color.white, .82f);
                tint.a = Mathf.Min(1, light + burst);
                star.color = tint;
            }
        }

        private void Update()
        {
            if (player == null) return;
            trail?.Tick(Time.unscaledDeltaTime);
            float now = Time.unscaledTime;
            if (facets != null) AnimateFacets(now);
            foreach (LightMarker light in lights.Values)
            {
                float grow = Mathf.Clamp01((now - light.born) / .18f);
                light.root.localScale = Vector3.one * grow * (1 + .07f * Mathf.Sin(now * 3.2f + light.phase)) * actorShown;
            }
            float pulse = .5f + .5f * Mathf.Sin(now * 6);
            float shown = actorShown;
            if (rim != null && rim.color.a != shown) rim.color = new Color(1, 1, 1, shown);
            if (pushArrow.enabled)
            {
                float fade = (.90f + .10f * pulse) * shown;
                pushArrow.color = new Color(DebtColor.r, DebtColor.g, DebtColor.b, fade);
                pushOutline.color = new Color(ArrowInk.r, ArrowInk.g, ArrowInk.b, fade);
            }
            if (boardMaterial != null)
                boardMaterial.SetFloat("_HintAlpha", (.75f + .25f * pulse) * shown);
            if (settleMark.enabled)
            {
                var mark = canSettle ? DebtColor : CornerColor;
                mark.a = (.73f + .27f * pulse) * actorShown;
                settleMark.color = mark;
                settleMark.transform.localScale = Vector3.one * ((LargeBoard ? 1.66f : 1.08f) + .05f * pulse) * actorShown;
            }
        }

        private void OnDestroy()
        {
            if (boardMaterial != null) Destroy(boardMaterial);
            if (boardSprite != null)
            {
                Texture quad = boardSprite.texture;
                Destroy(boardSprite);
                if (quad != null) Destroy(quad);
            }
            if (boardTexture != null) Destroy(boardTexture);
        }

        // 只在实际移动时留下光迹。每格按距离采样，快放和低帧率下发光点的数量一致。
        private sealed class PieceTrail
        {
            private struct Spark
            {
                public SpriteRenderer image;
                public Vector3 origin, velocity;
                public float age, duration, size, spin;
                public Color color;
            }

            private readonly Spark[] sparks = new Spark[24];
            private readonly PieceAppearance piece;
            private readonly Color tint;
            private readonly Sprite glint = Shapes.Glint;
            private readonly Sprite dot = Shapes.Disc;
            private readonly int tier;
            private int cursor;
            private float distance;

            public PieceTrail(Transform root, PieceAppearance piece)
            {
                this.piece = piece;
                tint = PieceLooks.Accent(piece);
                tier = PieceLooks.Tier(piece);
                var pool = new GameObject("PieceTrail").transform;
                pool.SetParent(root, false);
                for (int i = 0; i < sparks.Length; i++)
                {
                    sparks[i].image = Draw("Spark", pool, glint, Color.clear, 7);
                    sparks[i].image.enabled = false;
                }
            }

            public void Clear()
            {
                distance = 0;
                foreach (var spark in sparks) spark.image.enabled = false;
            }

            public void Move(Vector3 from, Vector3 to)
            {
                float length = Vector3.Distance(from, to);
                if (length <= 0) return;
                float spacing = .34f - tier * .046f;
                for (float d = spacing - distance; d <= length; d += spacing)
                {
                    float side = cursor % 2 == 0 ? 1 : -1;
                    var drift = piece == PieceAppearance.Phoenix ? new Vector3(.12f * side, 1f)
                        : piece == PieceAppearance.Frost ? new Vector3(.24f * side, -.56f)
                        : Vector3.Cross(Vector3.forward, to - from).normalized * side * .94f;
                    Emit(Vector3.Lerp(from, to, d / length), drift, .16f, .29f);
                }
                distance = (distance + length) % spacing;
            }

            public void Burst(Vector3 center)
            {
                int count = 4 + 2 * tier;
                for (int i = 0; i < count; i++)
                {
                    float angle = 2 * Mathf.PI * i / count;
                    Vector3 direction = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle));
                    Vector3 velocity = direction * 1.24f;
                    if (piece == PieceAppearance.Phoenix) velocity.y += .75f;
                    if (piece == PieceAppearance.MoonDragon) velocity += Vector3.Cross(Vector3.forward, direction) * 1.12f;
                    Emit(center + direction * .38f, velocity, .26f, .39f);
                }
            }

            private void Emit(Vector3 origin, Vector3 velocity, float size, float duration)
            {
                ref Spark spark = ref sparks[cursor];
                spark.origin = origin;
                spark.velocity = velocity;
                spark.age = 0;
                spark.duration = duration;
                spark.spin = (cursor % 2 == 0 ? 1 : -1) * 130f;
                bool star = piece == PieceAppearance.Frost || cursor % 2 == 0;
                spark.size = star ? size * 1.6f : size * .57f;
                spark.color = !star && piece == PieceAppearance.MoonDragon
                    ? new Color(.30f, 1f, .87f) : Color.Lerp(tint, Color.white, star ? .48f : .08f);
                spark.image.sprite = star ? glint : dot;
                spark.image.enabled = true;
                Paint(ref spark);
                cursor = (cursor + 1) % sparks.Length;
            }

            public void Tick(float delta)
            {
                for (int i = 0; i < sparks.Length; i++)
                {
                    ref var spark = ref sparks[i];
                    if (!spark.image.enabled) continue;
                    spark.age += delta;
                    if (spark.age >= spark.duration) spark.image.enabled = false;
                    else Paint(ref spark);
                }
            }

            private static void Paint(ref Spark spark)
            {
                float t = spark.age / spark.duration;
                var tr = spark.image.transform;
                tr.localPosition = spark.origin + spark.velocity * spark.age;
                tr.localRotation = Quaternion.Euler(0, 0, t * spark.spin);
                tr.localScale = Vector3.one * (spark.size * (1 - .55f * t));
                spark.color.a = 1 - t * t;
                spark.image.color = spark.color;
            }
        }

        private static SpriteRenderer Draw(string label, Transform parent, Sprite sprite, Color color, int order)
        {
            var marker = new GameObject(label, typeof(SpriteRenderer));
            marker.transform.SetParent(parent, false);
            SpriteRenderer renderer = marker.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.color = color; renderer.sortingOrder = order;
            return renderer;
        }

    }
}
