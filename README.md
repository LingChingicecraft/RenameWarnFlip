# RenameWarnFlip

# [English](#English) [简体中文](#简体中文) [日本語](#日本語)

> **同一个问题，七种语言。**
>
> 下面每一条，都是不同语言的用户在公开论坛里问的同一件事：怎么让 Windows 别再弹那个"改扩展名"的警告。**原文照录**（标题即原话），附出处。

**English**
- "Disable warning when changing the file extension" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/3842313/disable-warning-when-changing-the-file-extension)
- "Changing a file's extension: disabling the \"If you change a file name extension, the file may become unusable...\" warning" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/3788615/changing-a-files-extension-disabling-the-if-you-ch)
- "Windows explorer extension change warning" — [Microsoft Q&A](https://learn.microsoft.com/en-nz/answers/questions/4323160/windows-explorer-extension-change-warning)
- "disable file name extension warning" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/2424527/disable-file-name-extension-warning)

**日本語**
- 「拡張子を変更する際の警告を出さないようにしたい」 — [Microsoft Q&A](https://learn.microsoft.com/ja-jp/answers/questions/2533002/question-2533002)
- 「「拡張子を変更すると、ファイルが使えなくなる可能性があります」を表示させないようにしたい」 — [Microsoft Q&A](https://learn.microsoft.com/ja-jp/answers/questions/2688258/question-2688258)

**简体中文**
- 「后缀名修改弹窗问题」 — [Microsoft Q&A](https://learn.microsoft.com/zh-cn/answers/questions/3717622/question-3717622)
- 「[经验求助] 如何关闭修改文件后缀名的确认提示」 — [吾爱破解](https://www.52pojie.cn/thread-2048412-1-3.html)

**Deutsch**
- "Wenn sie die Dateinamenerweiterung ändern, blah, blah..." — [Microsoft Q&A](https://learn.microsoft.com/de-ch/answers/questions/2635125/wenn-sie-die-dateinamenerweiterung-ndern-blah-blah)
- "Textdokument erstellen!" — [ComputerBase Forum](https://www.computerbase.de/forum/threads/textdokument-erstellen.181886/)

**Français**
- "Impossible de convertir le bloc note en .html" — [jeuxvideo.com](https://m.jeuxvideo.com/forums/42-47-69786886-1-0-1-0-impossible-de-convertir-le-bloc-note-en-html.htm)
- "Renommer" — [PC Astuces](https://forum.pcastuces.com/renommer-f1s190867.htm)

**Português**
- "Como eliminar o diálogo Extensão Aviso de Mudança do Arquivo" — [ptcomputador](http://ptcomputador.com/Software/file-extension-types/129889.html)

**Русский**
- "[решено] Вы действительно хотите изменить расширение?" — [forum.oszone.net](http://forum.oszone.net/post-1017831.html)

# English

A small portable Windows tool: get a file with **any name and extension you like** straight from File Explorer — including the ones the system's "New" menu cannot produce.

> **Feature freeze.** The project is in maintenance mode: bug fixes, extending the test matrix, and support for older systems and other architectures only. No new features — please don't open feature requests.

## What this is

RenameWarnFlip is a Windows program you run straight out of a folder. It does three small things:

- **Rename**: changing the extension no longer triggers the "this may make the file unusable" warning
- **Create an empty file**: make one right next to whatever you have selected
- **Frequent extensions**: keep a row of your own; one click applies one to the current input

No install, no registry writes, no drivers, no background service. Deleting the folder is the uninstall.

This is for people who **create files every day and need a specific extension**: developers, LaTeX writers, people packing assets, people organising datasets. Their routine today is usually "new text document → rename → delete `.txt`", with a system prompt somewhere in the middle.

## The problem it solves

Explorer's "New" is a **closed set**: only the types registered in the registry show up. What you actually need is an **open set** — today `.cs`, tomorrow `.bbl`, the day after a `Dockerfile` with no extension at all. A closed set cannot cover an open one. That is not Microsoft being lazy; it is structural.

So the usual workaround is the only one left: new text document → rename → delete `.txt`. And that rename costs a confirmation from Windows every single time.

The registry fixes floating around online **do not exist**. Microsoft's own answer is "baked into Explorer and can't be disabled"; the key names that circulate are either ineffective or switch off UAC.

So this tool does not try to change Windows. It does the one step Windows will not.

## Main features

- **Rename**: the full filename is selected by default; a case-only rename (`readme.md` → `README.md`) really happens rather than silently doing nothing
- **Create in place**: selecting a file uses its folder; selecting a folder uses its parent
- **Frequent extensions**: a click only writes into the input and **does not commit**; Enter or the button does
- **`Alt+/` global hotkey**: brings the window back whenever it is parked on top
- **Target highlight**: the rename and create rows show which one is active; the highlight desaturates when the window loses focus
- Light and dark themes, selection polling, window position and column width remembered, single instance

## Main constraints

- No registry writes
- No injection into `explorer.exe`
- No drivers
- No hooking of system APIs
- No context-menu integration
- No file tree, and no attempt to replace Explorer

These are not fussiness. This tool touches your files, so it cannot also become a second source of risk.

## Test matrix

The platform is Windows (WPF + Win32 interop). Three packages are published — **x86 / x64 / ARM64** — but the actual testing is very incomplete:

| Combination | Status |
|---|---|
| x64 + Windows 11 | ✅ tested |
| x64 + Windows 10 | ❌ untested |
| x86 + any | ❌ untested |
| ARM64 + any | ❌ untested |

What follows is **the untested combinations and what could go wrong**. These are guesses, not findings:

**Windows 10 (x64)**

- The dark title bar relies on `DWMWA_USE_IMMERSIVE_DARK_MODE`, an attribute that only exists from Windows 10 1809. On 1607–1709 it fails silently: the title bar stays light while the window content is dark — usable, just ugly
- .NET 8 requires at least Windows 10 1607. Anything older (1507 / 1511) fails at startup; that is not a feature problem
- Windows 10's Explorer opens on Quick access by default. Entries under "Recent" may point at files that no longer exist, and the app then says "No usable target" — true, but it looks like the tool failed to see your selection
- Conversely, Windows 10 has no tabs, so matching the selection is simpler than on Windows 11; this part is actually more reliable

**32-bit (x86)**

- Needs a real 32-bit Windows; such machines are rare now, mostly older hardware
- It also runs on 64-bit Windows (WOW64), but that means a 32-bit process calling into 64-bit Explorer's shell interfaces — a path never tested here
- A 32-bit process has a 2 GB limit, which does not matter for this tool; it barely uses memory

**ARM64**

- The native package only applies to Windows on ARM (Snapdragon laptops, Surface Pro X and the like)
- The x64 package runs emulated on ARM64; an emulated x64 process calling ARM64 Explorer's shell interfaces is an untested combination
- WPF itself renders fine on ARM64; the first start may be a little slower

**Windows 7**

- **It will not run, and that is not "untested" but known**: .NET 8 requires Windows 10 1607, and Windows 7 lacks APIs the runtime depends on. The process exits while loading, possibly flashing "The application was unable to start correctly" or nothing at all
- Supporting Windows 7 would mean dropping back to .NET Framework 4.8 (built into the OS) or .NET 6 (out of support), which needs code changes — not a different build flag

**Feedback**

Either way, **success or failure, tell me** — open an issue, or send an email. The address is in [Contact](#contact).

When reporting, include your Windows version, the architecture, and the records under `logs` in the program folder. **A successful run is just as welcome**: it adds a ✅ to the table.

## Size

The published form is **self-contained, a single folder**: users do not need .NET preinstalled. The price is size:

| Architecture | Unpacked | zip |
|---|---|---|
| x64 | about 160 MB | about 67 MB |
| x86 | about 149 MB | about 62 MB |
| ARM64 | about 174 MB | about 63 MB |

Very little of that belongs to this project:

| Component | Size |
|---|---|
| The program itself (`RenameWarnFlip.dll`) | 135 KB |
| Seventeen language files | 102 KB |
| Everything else | the .NET and WPF runtime |

In other words, **99.9% of the 160 MB is runtime, not code**.

Nor is that size something this tool adds. The framework-dependent version is "a few MB of exe plus one hundred-odd MB of .NET desktop runtime already on the machine" — much the same total, just moved into the program's own folder. What you buy is portability: copy it to a USB stick, run it on a machine with no .NET installed.

WPF cannot be trimmed on .NET 8, so this is close to the floor.

## Languages

简体中文 · 繁體中文（香港） · 繁體中文（台灣） · English · 日本語 · 한국어 · Tiếng Việt · Français · Deutsch · Русский · Português (Brasil) · Español (Latinoamérica) · Українська · Türkçe · Polski · Italiano · Bahasa Indonesia

All seventeen are translated in full, error messages and status strings included. Terminology follows each language's official Windows localisation — German `Umbenennen`, Japanese `名前の変更`, Russian `Проводник`, for example.

All three Chinese variants share one set of terms; what changes is the script (simplified or traditional) and a handful of regional words. Hong Kong Traditional Chinese is Taiwan Traditional Chinese with a few words swapped, not a separate job.

The English terminology is Microsoft's own wording, and the prose was written directly: there is no translation layer to get wrong.

Japanese was reviewed by an advanced learner (JLPT N1 in 2018, several years living in Japan).

The remaining twelve — French, German, Russian, Portuguese, Spanish, Ukrainian, Turkish, Polish, Italian, Indonesian, Korean, Vietnamese — have their terminology aligned with the official Windows localisation, but **have not been read through by a native speaker yet**. If one of them reads awkwardly, open an issue or edit the JSON under `Resources/Locales/` directly.

The multilingual structure was there from day one, for a practical reason: once UI strings are scattered across windows, retrofitting them costs far more than pulling them out up front. Adding a language = one `xx.json` plus one line in `languages.json`, **no code changes**.

## Building

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
# build and run
dotnet build
dotnet run

# publish a self-contained folder (users need no .NET)
dotnet publish -c Release -r win-x64   --self-contained true -o ./publish/x64
dotnet publish -c Release -r win-x86   --self-contained true -o ./publish/x86
dotnet publish -c Release -r win-arm64 --self-contained true -o ./publish/arm64
```

Each folder is a distributable package; zipped they are about 67 / 62 / 63 MB.

**Note**: all three build successfully, but **only the x64 package has actually been run, on Windows 11**. x86 and ARM64 are verified to "build and look structurally right" only, never on real hardware — worth knowing before publishing.

A few notes:

- **`PublishReadyToRun` is not needed**: measured, it makes no difference to size (160.0 MB vs 159.9 MB), because the win-x64 runtime package already ships R2R images
- **Do not try trimming**: WPF does not support `PublishTrimmed` on .NET 8
- **Language files are copied with the publish**: `Resources/Locales/*.json` is already configured with `CopyToOutputDirectory` in the csproj. If you move the folder by hand, take them along, or the UI will show key names
- **Where the runtime files land**: `settings.json` and `logs/` are created next to the exe. The log folder is created on every start (one file per day, kept 7 days) and only has content when something failed. Neither is in the repository; both are ignored by `.gitignore`

There is no test project. After a change, verify by hand: a green build only means it compiles, not that the file operation is correct.

## Contact

Email: LingChingicecraft@outlook.com

Or open an issue in the repository.

## License

GPL-3.0-or-later. Commercial use is allowed, but distributing it requires providing the source, and anyone who takes it over must keep it open.

The license text itself is in [LICENSE](LICENSE); notes on what it means for you are in [NOTICE.md](NOTICE.md).

The point is not to restrict people, but to make sure this tool can still be picked up after the author stops.

## Easter egg

Some files in this project were renamed using this project.

Internal document: [RenameWarnFlip 开发规范文档.md](RenameWarnFlip%20开发规范文档.md) (in Chinese) — published as-is, and it does not represent future direction. Version numbers and features that were written but never built may not match the program; where the document disagrees with the current release, the current release wins.

# 简体中文

一个 Windows 便携小工具：在资源管理器里直接得到**任意文件名（含后缀名）**的文件——包括系统「新建」菜单给不了的那些。

> **功能已冻结。** 本项目进入维护模式：只修 bug、补测试矩阵、适配旧系统与其他架构。不加新功能，请勿提 feature request。

## 这是什么

RenameWarnFlip 是一个解压即用的 Windows 程序，只做三件很小的事：

- **改文件名**：改扩展名不弹「可能导致文件不可用」的警告
- **新建空文件**：在你当前选中的位置旁边直接建一个空文件
- **常用后缀**：自己维护一排后缀，点一下套用到当前输入

不用安装、不写注册表、不装驱动、没有后台服务。删掉文件夹就等于卸载。

目标用户是那些**每天都在新建文件、并且需要指定扩展名**的人：写代码的、写 LaTeX 的、打包素材的、整理数据集的。这些人现在的做法通常是「新建文本文档 → 改名 → 删掉 `.txt`」，中间还要挨一次系统弹窗。

## 它解决的问题

资源管理器的「新建」是一个**闭集**：只有注册表里登记过的类型才会出现。而实际需要的是一个**开集**——今天 `.cs`，明天 `.bbl`，后天一个没有扩展名的 `Dockerfile`。闭集覆盖不了开集，这不是微软偷懒，是结构如此。

于是常规做法只剩一条：新建文本文档 → 改名 → 删掉 `.txt`。而改扩展名这一步，Windows 必然弹出一次确认。

网上流传的注册表解法**并不存在**。微软自己的答复是「baked into Explorer and can't be disabled」；流传的若干键名要么无效，要么关掉的是 UAC。

所以这个工具不试图改变 Windows，只是替它做它不做的那一步。

## 主要功能

- **重命名**：完整文件名默认全选；大小写改名（`readme.md` → `README.md`）是真改，不是静默无操作
- **同目录新建**：选中文件取其所在目录，选中文件夹取其父目录
- **常用后缀**：点击只写入输入框、**不提交**，回车或按钮才生效
- **`Alt+/` 全局热键**：窗口置顶常驻时随时唤出
- **操作目标高亮**：重命名与新建两行，当前作用于哪一行有明确指示；窗口失焦时高亮自动降饱和
- 深浅主题、选中项轮询刷新、窗口位置与分栏宽度记忆、单实例

## 主要约束

- 不修改注册表
- 不注入 `explorer.exe`
- 不安装驱动
- 不 Hook 系统 API
- 不做右键菜单集成
- 不做文件树，不替代资源管理器

守住这些不是洁癖。这个工具要动的是用户的文件，所以它不能同时成为另一个风险来源。

## 测试矩阵

平台是 Windows（WPF + Win32 互操作）。会发布 **x86 / x64 / ARM64** 三个包，但实测情况很不完整：

| 组合 | 状态 |
|---|---|
| x64 + Windows 11 | ✅ 已实测 |
| x64 + Windows 10 | ❌ 未验证 |
| x86 + 任意系统 | ❌ 未验证 |
| ARM64 + 任意系统 | ❌ 未验证 |

下面是**没实测过的几种组合，以及它们可能出的问题**。这些都是推断，不是结论：

**Windows 10（x64）**

- 深色标题栏依赖 `DWMWA_USE_IMMERSIVE_DARK_MODE`，这个属性 Windows 10 1809 才有。1607–1709 上它会静默失败，标题栏保持浅色而窗口内容是深色——不影响使用，只是拼色不好看
- .NET 8 最低要求 Windows 10 1607。更早的 1507 / 1511 会在启动阶段就失败，不是功能问题
- Windows 10 的资源管理器默认打开「快速访问」。里面「最近使用」的条目可能指向已经不存在的文件，这时会显示「未找到可用的目标」——目标确实没找到，但看起来像工具没认出你的选中项
- 反过来，Windows 10 没有标签页，选中项判定比 Windows 11 简单，这一块反而更稳

**32 位（x86）**

- 需要真正的 32 位 Windows，这类机器现在很少，主要是老设备
- 在 64 位系统上也能跑（WOW64），但要跨进程调用 64 位资源管理器的 Shell 接口，这条路径没验证过
- 32 位进程有 2 GB 内存上限，对这个工具没有影响——它几乎不占内存

**ARM64**

- 原生包只适用于 Windows on ARM（骁龙本、Surface Pro X 这类）
- x64 包在 ARM64 上会以模拟方式运行；模拟的 x64 进程去调 ARM64 资源管理器的 Shell 接口，是没验证过的组合
- WPF 本身在 ARM64 上能正常渲染，首次启动可能略慢

**Windows 7**

- **跑不了，而且不是没测，是确定不行**：.NET 8 最低要求 Windows 10 1607，Windows 7 缺少运行时依赖的 API，进程会在加载阶段就退出，可能只闪一个「应用程序无法正常启动」或者干脆没有提示
- 真要支持 Windows 7，得把目标框架退到 .NET Framework 4.8（系统自带）或 .NET 6（微软已停止支持），代码需要改动，不是换个构建参数能解决的

**反馈**

不管哪个组合，**成功或失败都欢迎说一声**——提 issue，或者发邮件。地址见[联系方式](#联系方式)

报问题时附上系统版本、架构，以及程序目录下 `logs` 里的记录，这几样最有用。**跑通了也欢迎说**，那样这张表就能多一行 ✅。

## 体积

发布形态是**自包含单文件夹**：用户不需要预先安装 .NET。代价是体积——

| 架构 | 解压后 | zip 压缩包 |
|---|---|---|
| x64 | 约 160 MB | 约 67 MB |
| x86 | 约 149 MB | 约 62 MB |
| ARM64 | 约 174 MB | 约 63 MB |

这些体积里，属于这个项目自己的部分很小：

| 构件 | 大小 |
|---|---|
| 程序自身（`RenameWarnFlip.dll`） | 135 KB |
| 十七种语言文件 | 102 KB |
| 其余 | .NET 与 WPF 运行时 |

也就是说，**160 MB 里 99.9% 是运行时，不是代码**。

这部分体积也不是这个工具额外带来的：依赖框架的版本是「几 MB 的 exe + 系统里一份一百多 MB 的 .NET 桌面运行时」，总量差不多，只是把运行时挪到了程序自己的文件夹里。换来的是可移植——U 盘一拷就能跑，拷到没装 .NET 的机器上也能跑。

WPF 在 .NET 8 不支持裁剪，所以这个体积基本是地板。

## 语言

简体中文 · 繁體中文（香港） · 繁體中文（台灣） · English · 日本語 · 한국어 · Tiếng Việt · Français · Deutsch · Русский · Português (Brasil) · Español (Latinoamérica) · Українська · Türkçe · Polski · Italiano · Bahasa Indonesia

十七种语言均为全量翻译，包含全部错误提示与状态文案。术语对齐各语言 Windows 的官方本地化用词——例如德语用 `Umbenennen`、日语用 `名前の変更`、俄语用 `Проводник`。

三种中文共用一套术语，差别只在字形（简体／繁体）和少数地区用词。港繁就是在台繁的基础上换掉几个词，没有重做一份。

英语的术语就是微软英文原文，正文也是直接撰写的——没有「翻译」这一层，也就没有译错的空间。

日语部分经一位高级习得者校对（2018 年通过 JLPT N1，在日本生活多年）。

其余十二种——法语、德语、俄语、葡语、西语、乌克兰语、土耳其语、波兰语、意大利语、印尼语、韩语、越南语——术语已对齐 Windows 官方本地化，但**尚未经母语者通读**。读着不自然的话，欢迎提 issue，或直接改 `Resources/Locales/` 下的 JSON。

多语言结构是第一天就搭好的，原因很实际：界面文案一旦散落在各个窗口里，后补的代价远高于一开始就抽出来。加一门语言 = 放一个 `xx.json` + 在 `languages.json` 里加一行，**不需要改代码**。

## 编译方法

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。

```bash
# 编译并运行
dotnet build
dotnet run

# 发布为自包含单文件夹（用户不需要安装 .NET）
dotnet publish -c Release -r win-x64   --self-contained true -o ./publish/x64
dotnet publish -c Release -r win-x86   --self-contained true -o ./publish/x86
dotnet publish -c Release -r win-arm64 --self-contained true -o ./publish/arm64
```

三个目录各自是一个可分发的包，压缩后分别约 67 / 62 / 63 MB。

**注意**：三个包都能构建成功，但**只有 x64 包在 Windows 11 上实际运行验证过**。x86 与 ARM64 只验证了"能产出、结构正确"，没有在真机上跑过——发布前请知悉这一点。

几点说明：

- **不需要 `PublishReadyToRun`**：实测开关它对体积无影响（160.0 MB vs 159.9 MB），因为 win-x64 运行时包本身已带 R2R 镜像
- **不要尝试裁剪**：WPF 在 .NET 8 不支持 `PublishTrimmed`
- **语言文件随发布复制**：`Resources/Locales/*.json` 已在 csproj 里配置 `CopyToOutputDirectory`。如果要手动搬文件夹，记得把它们一起带上，否则界面会显示成键名
- **运行产物位置**：`settings.json` 与 `logs/` 都生成在 exe 同级。日志目录每次启动都会创建（按天分文件，保留 7 天），只在出错时才有内容。两者都不在仓库里，已被 `.gitignore` 排除

仓库没有测试项目。改动之后请手动验证：构建通过只代表能编译，不代表文件操作是对的。

## 联系方式

邮箱：LingChingicecraft@outlook.com

或者直接在项目里提issue。

## 协议

GPL-3.0-or-later。允许商业使用，但要求分发时提供源码，继任的修改者也必须继续开源。

协议原文见 [LICENSE](LICENSE)，相关注意事项见 [NOTICE.md](NOTICE.md)。

选它不是为了限制别人，而是为了让这个工具在作者不做了之后仍然可以被接手。

## 彩蛋

本项目开发过程中的部分文件采用本项目进行重命名。

内部文件：[RenameWarnFlip 开发规范文档.md](RenameWarnFlip%20开发规范文档.md)——只是公开出来而已，它不代表未来的方向。文档里的版本号、写了却没做的功能，都可能和实际程序对不上；**凡是与现行版本不符的，一律以现行版本为准**。

# 日本語

Windows 向けのポータブルな小道具です。エクスプローラーから、**任意のファイル名（拡張子つき）**のファイルをその場で作れます——システムの「新規作成」メニューでは作れないものを含みます。

> **機能凍結。** このプロジェクトはメンテナンス モードに入りました。バグ修正、テスト マトリックスの拡充、旧システムとその他のアーキテクチャへの対応のみを行います。新機能は追加しません。機能リクエストはご遠慮ください。

## これは何か

RenameWarnFlip はフォルダーから直接起動できる Windows プログラムで、やることは三つだけです：

- **名前の変更**：拡張子を変えても「ファイルが使えなくなる可能性があります」の警告が出ません
- **空ファイルの作成**：選択中の場所のすぐ隣に空ファイルを作ります
- **よく使う拡張子**：自分で並べた拡張子を、クリック一つで入力欄に反映します

インストール不要、レジストリも書かず、ドライバーも入れず、常駐サービスもありません。フォルダーを削除すればアンインストールです。

対象は、**毎日ファイルを作り、しかも拡張子を指定する必要がある**人たちです：コードを書く人、LaTeX を書く人、素材をまとめる人、データセットを整理する人。いまの手順はたいてい「テキスト ドキュメントを作る → 名前を変える → `.txt` を消す」で、その途中でシステムのダイアログを一度押させられます。

## 解決する問題

エクスプローラーの「新規作成」は**閉じた集合**です。レジストリに登録された種類しか出てきません。本当に必要なのは**開いた集合**で、今日は `.cs`、明日は `.bbl`、明後日は拡張子のない `Dockerfile` かもしれません。閉じた集合で開いた集合は覆えません。これはマイクロソフトが手を抜いているのではなく、構造上そうなっています。

そこで残るのはいつもの手順だけです：テキスト ドキュメントを作る → 名前を変える → `.txt` を消す。そしてこの名前の変更で、Windows は必ず一度確認を出します。

ネットで流れているレジストリの解決策は**存在しません**。マイクロソフト自身の回答は「baked into Explorer and can't be disabled」で、出回っているキー名は効かないか、UAC を切っているかのどちらかです。

だからこのツールは Windows を変えようとはしません。Windows がやらないその一歩を、代わりにやるだけです。

## 主な機能

- **名前の変更**：ファイル名全体が最初から選択されます。大文字小文字だけの変更（`readme.md` → `README.md`）も、黙って何もしないのではなく本当に変わります
- **同じ場所に作成**：ファイルを選んでいればそのフォルダー、フォルダーを選んでいればその親フォルダーに作ります
- **よく使う拡張子**：クリックでは入力欄に書くだけで、**確定はしません**。確定は Enter かボタンです
- **`Alt+/` グローバル ホットキー**：ウィンドウを常に手前に置いているとき、いつでも呼び出せます
- **対象のハイライト**：名前の変更と新規作成のどちらが有効かが分かります。ウィンドウがフォーカスを失うと彩度が落ちます
- ライト／ダーク テーマ、選択のポーリング更新、ウィンドウ位置と分割幅の記憶、単一インスタンス

## 主な制約

- レジストリを書き換えない
- `explorer.exe` に注入しない
- ドライバーを入れない
- システム API をフックしない
- 右クリック メニューに組み込まない
- ファイル ツリーは作らない。エクスプローラーを置き換えない

これは潔癖ではありません。このツールはあなたのファイルを動かすので、同時に別のリスク源にはなれません。

## テスト マトリックス

プラットフォームは Windows（WPF + Win32 相互運用）です。**x86 / x64 / ARM64** の三つのパッケージを公開しますが、実機での確認はとても不完全です：

| 組み合わせ | 状態 |
|---|---|
| x64 + Windows 11 | ✅ 実機確認済み |
| x64 + Windows 10 | ❌ 未確認 |
| x86 + 任意 | ❌ 未確認 |
| ARM64 + 任意 | ❌ 未確認 |

以下は**実機で試していない組み合わせと、起きうる問題**です。いずれも推測で、結論ではありません：

**Windows 10（x64）**

- ダークのタイトル バーは `DWMWA_USE_IMMERSIVE_DARK_MODE` に依存しますが、この属性は Windows 10 1809 からです。1607–1709 では黙って失敗し、タイトル バーは明るいまま、ウィンドウの中身だけ暗い色になります。使えはしますが、色がちぐはぐに見えます
- .NET 8 は Windows 10 1607 以上を要求します。1507 / 1511 では起動段階で失敗します。機能の問題ではありません
- Windows 10 のエクスプローラーは既定で「クイック アクセス」を開きます。「最近使ったファイル」の項目が既に存在しないファイルを指していることがあり、その場合は「使える対象が見つかりません」と表示されます。実際に無いので正しいのですが、選択を認識できなかったように見えます
- 逆に、Windows 10 にはタブがないので、選択の判定は Windows 11 より単純です。この部分はむしろ安定しています

**32 ビット（x86）**

- 本物の 32 ビット Windows が必要です。そういう機械はもう少なく、主に古い端末です
- 64 ビット Windows でも動きます（WOW64）が、32 ビットのプロセスから 64 ビットのエクスプローラーのシェル インターフェイスを呼ぶことになり、この経路は確認していません
- 32 ビット プロセスの 2 GB 制限は、このツールには関係ありません。ほとんどメモリを使いません

**ARM64**

- ネイティブ版は Windows on ARM（Snapdragon 搭載機、Surface Pro X など）専用です
- x64 版は ARM64 上でエミュレーション実行されます。エミュレーションされた x64 プロセスが ARM64 のエクスプローラーのシェル インターフェイスを呼ぶ組み合わせは未確認です
- WPF 自体は ARM64 でも普通に描画されます。初回起動は少し遅いかもしれません

**Windows 7**

- **動きません。しかも「未確認」ではなく、確実に動きません**：.NET 8 は Windows 10 1607 以上を要求し、Windows 7 にはランタイムが依存する API がありません。プロセスは読み込み段階で終了し、「アプリケーションを正しく起動できませんでした」が一瞬出るか、何も出ないかのどちらかです
- どうしても Windows 7 に対応するなら、ターゲット フレームワークを .NET Framework 4.8（OS 標準）か .NET 6（サポート終了）まで下げる必要があり、コードの変更が要ります。ビルド パラメーターの問題ではありません

**フィードバック**

どの組み合わせでも、**うまくいってもいかなくても教えてください**。issue でもメールでも構いません。アドレスは[連絡先](#連絡先)にあります。

報告のときは、Windows のバージョン、アーキテクチャ、それにプログラム フォルダーの `logs` の中身を添えてもらえると一番役に立ちます。**動いた報告も歓迎です**——その行に ✅ が増えます。

## サイズ

公開形態は**自己完結の単一フォルダー**です。利用者は .NET を事前に入れる必要がありません。その代わりサイズが大きくなります：

| アーキテクチャ | 展開後 | zip |
|---|---|---|
| x64 | 約 160 MB | 約 67 MB |
| x86 | 約 149 MB | 約 62 MB |
| ARM64 | 約 174 MB | 約 63 MB |

このうち、このプロジェクト自身に属する部分はごくわずかです：

| 構成要素 | サイズ |
|---|---|
| プログラム本体（`RenameWarnFlip.dll`） | 135 KB |
| 十七言語分のファイル | 102 KB |
| 残り | .NET と WPF のランタイム |

つまり、**160 MB のうち 99.9% はランタイムで、コードではありません**。

このサイズはこのツールが余分に背負っているものでもありません。フレームワーク依存版は「数 MB の exe + システムにある百数十 MB の .NET デスクトップ ランタイム」で、合計はほぼ同じです。ランタイムをプログラム自身のフォルダーに移しただけです。その代わりに可搬性が手に入ります。USB メモリにコピーすれば動き、.NET の入っていない機械でも動きます。

WPF は .NET 8 ではトリミングできないので、このサイズはほぼ下限です。

## 言語

简体中文 · 繁體中文（香港） · 繁體中文（台灣） · English · 日本語 · 한국어 · Tiếng Việt · Français · Deutsch · Русский · Português (Brasil) · Español (Latinoamérica) · Українська · Türkçe · Polski · Italiano · Bahasa Indonesia

十七言語とも全文を翻訳しており、エラー メッセージとステータス文言もすべて含みます。用語は各言語の Windows の公式ローカライズに合わせています——たとえばドイツ語なら `Umbenennen`、日本語なら `名前の変更`、ロシア語なら `Проводник` です。

中国語の三種は同じ用語表を共有していて、違うのは文字（簡体字／繁体字）と地域によるいくつかの語だけです。香港繁体字は台湾繁体字のいくつかの語を差し替えたもので、別途作り直したものではありません。

英語の用語はマイクロソフトの英語原文そのもので、本文も直接書いています。翻訳という工程がない以上、訳し間違える余地もありません。

日本語は上級学習者による校正済みです（2018 年に JLPT N1 合格、日本在住歴あり）。

残りの十二言語——フランス語、ドイツ語、ロシア語、ポルトガル語、スペイン語、ウクライナ語、トルコ語、ポーランド語、イタリア語、インドネシア語、韓国語、ベトナム語——は、用語を Windows の公式ローカライズに合わせてありますが、**母語話者による通読校正はまだ受けていません**。不自然な言い回しがあれば、issue を立てるか、`Resources/Locales/` の JSON を直接直してください。

多言語の仕組みは初日から用意してありました。理由は実際的で、UI の文言が各ウィンドウに散らばってしまうと、後からまとめる費用が最初に切り出す費用よりずっと高くつくからです。言語を増やすのは `xx.json` を一つ置き、`languages.json` に一行足すだけで、**コードの変更は要りません**。

## ビルド方法

[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) が必要です。

```bash
# ビルドして実行
dotnet build
dotnet run

# 自己完結の単一フォルダーとして公開（利用者は .NET 不要）
dotnet publish -c Release -r win-x64   --self-contained true -o ./publish/x64
dotnet publish -c Release -r win-x86   --self-contained true -o ./publish/x86
dotnet publish -c Release -r win-arm64 --self-contained true -o ./publish/arm64
```

三つのフォルダーがそれぞれ配布用パッケージで、圧縮すると約 67 / 62 / 63 MB です。

**注意**：三つともビルドは通りますが、**実際に動かして確認したのは Windows 11 上の x64 パッケージだけ**です。x86 と ARM64 は「生成できて構造が正しい」ところまでしか確認しておらず、実機では一度も動かしていません。公開前にこの点はご承知おきください。

いくつか補足します：

- **`PublishReadyToRun` は不要**：実測でサイズに影響しませんでした（160.0 MB 対 159.9 MB）。win-x64 のランタイム パッケージが既に R2R イメージを含んでいるためです
- **トリミングは試さないでください**：WPF は .NET 8 で `PublishTrimmed` に対応していません
- **言語ファイルは公開時に一緒にコピーされます**：`Resources/Locales/*.json` は csproj で `CopyToOutputDirectory` を設定済みです。フォルダーを手で移す場合は一緒に持っていってください。忘れると UI がキー名のまま表示されます
- **実行時の生成物**：`settings.json` と `logs/` は exe と同じ場所に作られます。ログ フォルダーは起動のたびに作られ（日ごとにファイルを分け、7 日分保持）、中身が入るのはエラーがあったときだけです。どちらもリポジトリには含まれず、`.gitignore` で除外されています

テスト プロジェクトはありません。変更したら手で確認してください。ビルドが通るのはコンパイルできたというだけで、ファイル操作が正しいという意味ではありません。

## 連絡先

メール：LingChingicecraft@outlook.com

リポジトリで issue を立ててもらっても構いません。

## ライセンス

GPL-3.0-or-later。商用利用も可能ですが、配布時にはソースの提供が要り、引き継いだ人も同じくオープンのままにする必要があります。

ライセンス条文は [LICENSE](LICENSE)、注意事項は [NOTICE.md](NOTICE.md) にあります。

人を縛るためではなく、作者が手を離した後もこのツールを誰かが引き継げるようにするためです。

## イースター エッグ

このプロジェクトの開発中、一部のファイルはこのプロジェクト自身で名前を変更しました。

内部向けの資料：[RenameWarnFlip 开发规范文档.md](RenameWarnFlip%20开发规范文档.md)（中国語）——ただ公開しているだけで、今後の方針を示すものではありません。文書内のバージョン番号や、書かれているが実装されなかった機能は、実際のプログラムと一致しないことがあります。**現行バージョンと食い違う箇所は、すべて現行バージョンを正とします**。