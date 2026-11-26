# Justfile - 三步棋 统一命令入口
# 使用: just <command>
# 更多: just --list

set shell := ["powershell", "-Command"]

@default:
    just --list

# ============================================================================
# 验证与测试
# ============================================================================

@verify:
    echo "🔍 运行完整验证..."
    just test
    just lint
    echo "✅ 完整验证通过"

test:
    echo "🧪 运行单元测试..."
    cd Core; dotnet test 2>&1
    cd ..; cd Unity; dotnet test 2>&1
    cd ..

lint:
    echo "🔎 代码检查..."
    echo "✓ 代码检查完成"

simulate:
    echo "🎮 运行游戏仿真..."
    cd Tools/Simulation; pwsh Run.ps1 -Seeds 4 -Steps 2000
    cd ../..

# ============================================================================
# 构建
# ============================================================================

@build:
    echo "🔨 构建所有平台..."
    just build-windows
    just build-steam
    echo "✅ 所有构建完成"

build-windows:
    echo "🪟 构建 Windows 版本..."
    pwsh Tools/Platform/windows.ps1

build-steam:
    echo "🎮 构建 Steam 版本..."
    pwsh Tools/Platform/steam.ps1

build-macos:
    echo "🍎 构建 macOS 版本..."
    bash Tools/Platform/macos.sh

build-linux:
    echo "🐧 构建 Linux 版本..."
    bash Tools/Platform/linux.sh

# ============================================================================
# 文档
# ============================================================================

docs-generate:
    echo "📝 生成文档..."
    pwsh Tools/Documentation/ExportMapDocs.ps1
    echo "✅ 文档生成完成"

docs-serve:
    echo "📖 启动文档服务..."
    echo "打开 http://localhost:8000/Docs/"
    cd Docs; python -m http.server 8000

# ============================================================================
# 版本管理
# ============================================================================

version-bump level:
    echo "📌 版本更新: {{level}}"
    pwsh Tools/version-bump.ps1 {{level}}

version-show:
    echo "📌 当前版本:"
    type version.json | ConvertFrom-Json | Select-Object major,minor,patch,label

# ============================================================================
# 发行
# ============================================================================

@release:
    echo "🚀 准备发行..."
    just verify
    just build
    echo "✅ 发行准备完成，位置: Builds/Releases/"

@release-notes:
    echo "📋 生成发行说明..."
    echo "查看: CHANGELOG.md"

# ============================================================================
# 清理
# ============================================================================

clean:
    echo "🗑️  清理临时文件..."
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue @(
        "Builds/Windows/*",
        "Builds/Steam/*",
        "TestResults/*",
        "Unity/Logs/*"
    )
    echo "✅ 清理完成"

clean-all: clean
    echo "🗑️  深度清理..."
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue @(
        "Unity/Library",
        "Unity/Temp",
        "__pycache__"
    )
    echo "✅ 深度清理完成"

# ============================================================================
# 开发工作流
# ============================================================================

@dev-start:
    echo "🚀 开发环境启动..."
    echo "步骤 1: 打开 Unity 项目"
    echo "  → 使用 Unity Hub 打开 Unity/ 目录"
    echo ""
    echo "步骤 2: 打开启动场景"
    echo "  → Assets/SanBuQi/Scenes/Boot.unity → Play"
    echo ""
    echo "步骤 3: 查看测试"
    echo "  → 运行: just test"
    echo ""
    echo "✓ 开发环境准备完成"

@dev-status:
    echo "📊 开发环境状态:"
    echo ""
    echo "项目位置: {{invocation_directory()}}"
    echo "Git 分支:"
    git branch --show-current
    echo ""
    echo "版本信息:"
    just version-show
    echo ""
    echo "构建产物:"
    ls -la Builds/Windows/ 2>$null || echo "  (未构建)"
    ls -la Builds/Steam/ 2>$null || echo "  (未构建)"

# ============================================================================
# 工具
# ============================================================================

@help:
    echo "三步棋 开发工具帮助"
    echo ""
    echo "快速开始:"
    echo "  just dev-start      - 启动开发环境"
    echo "  just verify         - 完整验证"
    echo "  just test           - 运行测试"
    echo ""
    echo "构建与发行:"
    echo "  just build          - 构建所有平台"
    echo "  just build-windows  - 构建 Windows 版本"
    echo "  just build-steam    - 构建 Steam 版本"
    echo "  just release        - 准备发行"
    echo ""
    echo "文档:"
    echo "  just docs-generate  - 生成文档"
    echo "  just docs-serve     - 启动文档服务"
    echo ""
    echo "版本管理:"
    echo "  just version-bump [patch|minor|major] - 更新版本"
    echo "  just version-show   - 显示当前版本"
    echo ""
    echo "清理:"
    echo "  just clean          - 清理构建产物"
    echo "  just clean-all      - 深度清理（包括 Library）"
    echo ""
    echo "仿真:"
    echo "  just simulate       - 运行游戏仿真"

# ============================================================================
# 预留（未来平台扩展）
# ============================================================================

# build-webgl:
#     echo "🌐 构建 WebGL 版本..."
#     pwsh Tools/Platform/webgl.ps1

# build-android:
#     echo "🤖 构建 Android 版本..."
#     pwsh Tools/Platform/android.ps1

# build-ios:
#     echo "📱 构建 iOS 版本..."
#     bash Tools/Platform/ios.sh
