# RenameWarnFlip 开发规范文档

版本：1.3
最后更新：2026-11-25
协议：GPLv3
命名空间：WarnFlip
产品名：RenameWarnFlip
开发环境：VSCode + .NET CLI
目标框架：net8.0-windows

---

## 一、项目定位

一款为 Windows 用户设计的、开源的、零风险的重命名体验增强工具。核心价值是绕过资源管理器的扩展名警告，并在应用内提供比 Windows 更清晰的错误诊断。

**不做什么：**

- 不修改注册表
- 不注入 explorer.exe
- 不安装驱动
- 不 Hook 系统 API
- 不做占用进程诊断（不引入 Restart Manager，不枚举进程）
- 不替代资源管理器的浏览功能
- 不做右键菜单集成
- 不做文件树
- 不做实时监听选中变化

**核心承诺：**

- 绿色软件，零系统写入
- 删文件夹即卸载
- 自包含发布，用户不需要装 .NET
- 不碰注册表，不注入进程，不装驱动

---

## 二、功能范围

### 2.1 功能清单

| 类别 | 功能 | 优先级 |
|---|---|---|
| 核心 | 重命名文件/文件夹 | P0 |
| 核心 | 默认全选完整文件名 | P0 |
| 核心 | 绕过扩展名警告 | P0 |
| 核心 | 创建指定后缀的空文件 | P0 |
| 错误 | 错误分类与翻译 | P0 |
| 交互 | 全局热键（Alt+/） | P0 |
| 交互 | 窗口置顶 + 热键生命周期绑定 | P0 |
| 交互 | **操作目标（重命名/新建）显式选择 + 高亮指示** | P0 |
| 交互 | **后缀标签只写入、不提交** | P0 |
| 交互 | 后缀字典（无预置，用户自建） | P0 |
| 交互 | 选中项轮询刷新（四挡，高级设置） | P1 |
| 交互 | 窗口位置/大小记忆 | P1 |
| 交互 | 单实例 | P1 |
| UI | 说明窗口 | P1 |
| UI | 关于窗口 | P1 |
| UI | 高级设置窗口（轮询周期 + 主题） | P1 |
| UI | 深色模式 | P1 |
| UI | 首次运行引导 | P2 |
| i18n | JSON 方案，中英双语 | P1 |
| 存储 | 绿色软件，零系统写入 | P0 |
| 存储 | 只读模式检测 + 弹窗 | P0 |
| 存储 | settings.json 持久化 | P0 |
| 存储 | 日志（7 天滚动） | P1 |
| 分发 | 自包含单文件夹 | P0 |
| 分发 | winget / scoop 收录 | P1 |

### 2.2 功能交互定义

#### 操作目标（重命名 / 新建）

主界面有两个操作入口（重命名、新建）和一组后缀标签。后缀标签写进哪个输入框，
由「当前操作目标」决定。**目标必须由用户显式建立，程序不做任何推断。**

```text
状态机：单向锁存，只有一条边

  无目标 ──[用户聚焦某个输入框 / 点击某个提交按钮]──> 重命名 或 新建
  （建立后永不自动回退；只有重新启动应用才回到「无目标」）

建立目标：
  1. 点击 / Tab 到「重命名」输入框  → 目标 = 重命名
  2. 点击 / Tab 到「新建」输入框    → 目标 = 新建
  3. 点击 [重命名] / [创建] 按钮    → 目标 = 对应操作，并立即提交

建立瞬间的副作用：
  - 该行出现高亮竖条（见 §2.3）
  - 若目标为「重命名」→ 全选完整文件名（全选发生在目标建立时，不在载入选中项时）

提交点（唯二）：
  - 在目标输入框内按回车
  - 点击该目标对应的提交按钮

提交前必做：
  - 重新读一次资源管理器选中项（Shell COM），用这次读到的路径执行
  - 界面上显示的路径只是「上一次读到的缓存」，不作为操作依据

「无目标」态的表现：
  - 一次会话里只在启动后、用户第一次触碰输入区之前存在
  - 标题栏：RenameWarnFlip — 请点选「重命名」或「新建」
  - 后缀标签行禁用（灰），悬停提示「请先点选重命名或新建」
  - 按回车不执行任何操作，只在状态栏提示
  - [重命名] / [创建] 按钮照常可用——按钮本身就是选择

以下事件不构成「失去目标」（目标保持）：
  - 窗口失焦（点到别处）
  - 窗口最小化后恢复
  - 选中项发生变化
  - 选中项消失 —— 此时只禁用操作，目标不变
```

#### 重命名

```text
用户操作：资源管理器选中文件/文件夹 → 按 Alt+/（或点击应用内 [重命名] 按钮）
应用行为：
  1. 如果窗口最小化，恢复窗口
  2. 激活窗口并置顶
  3. 通过 Shell COM 获取资源管理器当前选中项路径（前台窗口优先，见 §3.2）
  4. 填入完整文件名到重命名框
  5. 不自动夺取键盘焦点 —— 不替用户选择操作目标
  6. 用户点击 / Tab 到重命名框 → 目标建立，此时全选完整文件名
  7. 用户输入新名字，按回车或点 [重命名] 提交
  8. 提交前重新读一次选中项，使用这次读到的路径
  9. 调用 RenameService.Rename()
 10. 成功后 SHChangeNotify 通知 Shell 刷新，并写状态栏（不弹窗）
 11. 失败后按错误分类显示文案（单一出口），不把原始异常甩给用户
```

#### 创建空文件

```text
用户操作：建立「新建」目标 → 在新建框输入文件名 → 按回车或点 [创建]
应用行为：
  1. 确定目标目录：
     - 选中文件   → 取其所在目录
     - 选中文件夹 → 取其父目录（同级）
     - 选中驱动器根 / UNC 根 → 没有父目录，就用它本身（不要报"请先选中"）
  2. 校验文件名：与重命名共用同一份 RenameValidator
     （路径分隔符、非法字符、系统保留名、尾随空格或点）
  3. 拼接路径
  4. 用 FileMode.CreateNew 创建 —— 由内核判定"已存在"，不做"先查后建"
  5. 已存在 → TargetExists 分类文案，不覆盖
  6. 成功后 SHChangeNotify 通知 Shell，并写状态栏；清空新建框以便连续创建
```

#### 后缀字典

后缀标签**永远不提交**，只把文本写进「当前操作目标」的输入框。

```text
用户操作：点击后缀标签
应用行为：
  1. 只写入「当前操作目标」对应的输入框，不提交
  2. 目标 = 重命名 → 写入重命名框
  3. 目标 = 新建   → 写入新建框
  4. 无目标 → 标签处于禁用态，点击无效果（标题栏显示提示，见「操作目标」）
  5. 写入后焦点留在该输入框，插入符置于末尾

写入规则：替换尾缀，不追加
  - 输入框为空 → 直接把标签文本当作整个名字（所以 .gitignore 能整名成立）
  - 输入框非空 → 从最后一个 '.' 处截断（仅当该 '.' 不在首位），再拼上标签
  - Main.txt  + .md → Main.md
  - Main.md   + .cs → Main.cs      （再点一下就纠正，不会变成 Main.md.cs）
  - Main.xaml.cs + .cs → Main.xaml.cs（不变，无害）
  - 不要用 Path.GetFileNameWithoutExtension()：它会把 .gitignore 当成完整主名

用户操作：点击 [+ 添加] → 输入新后缀 → 回车
应用行为：
  1. 不强制补 '.' 前缀（Makefile / Dockerfile / LICENSE 这类无扩展名条目也合法）
  2. 校验：非空、无路径分隔符、无非法字符、非系统保留名、不以空格或点结尾
     —— 复用与重命名同一份 RenameValidator，不另写一套
  3. 去重：不区分大小写（.CS 与 .cs 视为同一项）
  4. 追加到列表末尾并持久化；列表顺序即显示顺序，启动时不重排

用户操作：右键标签 → 删除 → 持久化
```

**约束：后缀列表不预置任何条目，首次使用时为空。**（不预设用户身份，与「不替用户做选择」同源）

#### 高级设置

```text
入口：主界面底栏 [高级设置]（模态，Owner = 主窗口）
出口：唯一出口为 [确定]；Alt+F4 等系统关闭路径同样落盘
落盘：关闭时统一写入 settings.json —— 以磁盘现有设置为基底，只覆盖本次改动的字段
      （新增字段不会被误清空）

分区（自上而下，可滚动）：

一、轮询周期（四挡，默认 250ms）
     100ms  即时
     250ms  推荐（平衡）
     500ms  省电
     1000ms 极省电
     - 内存即时生效（主窗口定时器立刻改周期），关闭时落盘
     - 未知或损坏的配置值 → 夹到最近挡位，不静默回落

二、主题（浅色 / 深色）
     - 选中即生效（替换资源字典），不等"确定"
     - 不跟随系统（不读注册表）
```

布局要求：`ScrollViewer` + 分区 `StackPanel`，`ResizeMode="CanResize"` 或
`SizeToContent="Height"`。**不要做成固定高度 + 单个控件** —— 它已经有第二个分区了，
将来还会长。

#### 语言切换

```text
位置：主界面底栏右侧链接簇最左，两个紧凑文字链接「中文 | EN」，当前语言高亮
生效：立即整界面生效，不需要重启
机制：与主题共用「替换资源字典」这一条路径
      —— 不采用遍历可视化树重设 Loc 绑定的做法（易漏、易半新半旧）
持久化：写入 settings.json 的 language 字段
首次运行：跟随系统 UI 语言；无匹配则按 §11.2 回退英文
```

#### 窗口置顶

```text
勾选置顶：
  1. Window.Topmost = true
  2. RegisterHotKey(Alt+/)
  3. 持久化设置

取消置顶：
  1. Window.Topmost = false
  2. UnregisterHotKey(Alt+/)
  3. 持久化设置

最小化：
  1. 热键保持不变（不注销）
  2. 用户按快捷键时自动恢复窗口

退出应用：
  1. UnregisterHotKey(Alt+/)
  2. 持久化当前状态
```

#### 单实例

```text
用户双击第二次 exe：
  1. 检测到已有实例运行
  2. 激活第一个实例的窗口
  3. 第二个实例退出
```

#### 窗口位置记忆

```text
应用启动：
  1. 读取 settings.json 中的窗口位置和大小
  2. 检测该位置是否在当前显示器范围内
  3. 如果在 → 使用记忆位置
  4. 如果不在（多显示器拔插）→ 回退到屏幕中央

应用关闭：
  1. 保存当前窗口位置和大小
```

#### 深色模式

```text
入口：高级设置窗口的「主题」分区（浅色 / 深色）
      —— 主界面不再放深色模式勾选框
生效：选中后立即替换 ResourceDictionary，不等"确定"
持久化：写入 settings.json 的 darkMode 字段
约束：所有控件用 DynamicResource 引用颜色
      与语言切换共用同一套「替换资源字典」机制

不跟随系统：
  - 不读注册表检测系统主题
  - 用户手动选择
```

### 2.3 主界面布局

目标 = 重命名、窗口处于活动状态时的形态（后缀行为用户已添加若干项的示例）：

```text
┌──────────────────────────────────────────────────────────────────────┐
│  RenameWarnFlip                                                      │
├──────────────────────────────────────────────────────────────────────┤
│  D:\project\config.txt                                [刷新选中项]   │
├──────────────────────────────────────────────────────────────────────┤
│ ▎重命名：[ config.txt                                            ] [重命名] │
│  新建：  [                                                      ] [创建]   │
├──────────────────────────────────────────────────────────────────────┤
│  常用后缀：                                                           │
│  [.cs] [.xaml.cs] [.md] [.lua] [+]                                    │
├──────────────────────────────────────────────────────────────────────┤
│                                                                      │
├──────────────────────────────────────────────────────────────────────┤
│                                        中文|EN [高级设置] [说明] [关于] │
└──────────────────────────────────────────────────────────────────────┘
```

`▎` = 3px 高亮竖条（见下）。目标是「新建」时竖条移到第 2 行。

#### 行结构

| 行 | 内容 | 高度 |
|---|---|---|
| 0 | 当前选中路径 + `[刷新选中项]` | Auto |
| 1 | `重命名：` + 输入框 + `[重命名]` | Auto |
| 2 | `新建：` + 输入框 + `[创建]` | Auto |
| 3 | `常用后缀：` 标签 | Auto |
| 4 | 后缀标签流（`WrapPanel`，**可换行**） | Auto + `MaxHeight` |
| 5 | 弹性占位 | `*` |
| 6 | 状态栏 + 右侧链接簇 | Auto |

- 行 1 / 行 2 用 `60 / * / 100` 三栏，**两个输入框左端严格对齐**
- 行 5 的空 `*` 是**有意的弹性占位**，把底栏压到底部，不是死空间
- 尺寸：`SizeToContent="Height"`、`MinHeight≈360`、`MaxHeight≈560`、宽度 620 起
- 后缀标签会随用户添加而增多，**必须按"会换行"设计**（首行 8 项左右就会换行）

#### 高亮与失焦：三层分离

| 层 | 规则 |
|---|---|
| **逻辑层** | 操作目标只由用户改变。失焦、最小化、选中项变化**都不复位** |
| **视觉层** | 活动窗口 → 竖条满色 + 标签 SemiBold；非活动窗口 → 竖条与标签**降饱和（约 40%）**，但目标不变 |
| **输入层** | 键盘焦点跟随系统，与目标无关 |

- 视觉层降饱和是必要的：本窗口常驻置顶，全亮会"视觉撒谎"（假装自己是活动窗口）并长期制造噪音
- 实现：对 `Window.IsActive` 做 `DataTrigger`，约 40% 时取主题的弱化色或 `Opacity`
- 竖条：每行包一个 `Border`，`BorderThickness="3,0,0,0"`，激活时 `BorderBrush` 取强调色

#### 三种界面状态

| 状态 | 标题栏 | 行 1 / 行 2 | 行 4 后缀 | 行 6 状态栏 |
|---|---|---|---|---|
| **无目标**（仅启动后） | `RenameWarnFlip — 请点选「重命名」或「新建」` | 都无竖条，标签均灰 | 标签禁用，**`[+]` 仍可用** | 空 |
| **目标 = 重命名** | `RenameWarnFlip` | 行 1 竖条，行 2 灰标签 | 可用 | 操作结果 |
| **无选中项** | `RenameWarnFlip` | 两个输入框 `IsEnabled=false` | 标签禁用，`[+]` 仍可用 | 不显示"请选择操作" |

**优先级：无选中项 > 无目标。** 两个未知同时出现时只报上游那条，不要让用户收到两句提示。

**为什么 `[+]` 不跟着禁用**：加后缀是**配置动作**，不依赖当前选中项；应用后缀才是**操作动作**，必须有目标。把配置一起禁掉，会让首装用户在还没有后缀列表时就先撞上一行死控件。

#### 硬约束

- **所有颜色走 `DynamicResource`**（主题可换，硬编码会在深色模式下翻车）
- **所有用户可见文案走 `{DynamicResource L_Key}`**（i18n：换语言靠替换资源字典，硬编码无法切换）
- 后缀标签 `Focusable="False"` —— 点标签不能抢走输入框焦点，否则目标会丢
- 后缀行初始**为空**（无任何预置项），首次使用时只有 `[+]`

---

## 三、边界管理

边界管理是本项目的核心工程内容。核心逻辑约 200 行，边界处理约 3000 行。

### 3.1 文件系统边界

| 边界情况 | 检测方式 | 处理策略 | 用户提示 |
|---|---|---|---|
| 文件被占用（共享冲突） | `IOException` + HResult `0x80070020` | 分类为共享冲突，提示用户关闭相关程序（不做进程诊断） | “文件正被其他程序占用。请关闭相关程序后重试。” |
| 目标已存在（文件） | 重命名前检查 `File.Exists(newPath)` | **不覆盖**，提示换一个名字 | “目标名字已被占用。请换一个名字。” |
| 目标已存在（文件夹） | 重命名前检查 `Directory.Exists(newPath)` | 不覆盖，提示 | “目标文件夹已存在，无法覆盖。” |
| 权限不足 | `UnauthorizedAccessException` | 分类为权限不足 | “权限不足。请尝试以管理员身份运行，或换一个目录。” |
| 路径过长 | 检查路径长度 > 260 | 尝试加 `\\?\` 前缀 | “路径过长，已尝试兼容模式。如仍失败，请缩短路径。” |
| 文件名非法字符 | 正则校验 | 阻止提交 | “文件名包含非法字符：\ / : * ? " < > |” |
| 保留名 | 校验 CON/PRN/AUX/NUL/COM1-9/LPT1-9 | 阻止提交 | “该名称为系统保留名，不可使用。” |
| 结尾空格或点 | 校验 | 阻止提交 | “文件名不能以空格或点结尾。” |
| UNC 路径 | 检测 `\\` 开头 | 正常处理，注意权限 | 无特殊提示 |
| 符号链接 | 检测 `FileAttributes.ReparsePoint` | 提示用户 | “这是一个符号链接，重命名可能影响链接目标。” |
| 只读文件 | 检测 `FileAttributes.ReadOnly` | 提示 | “文件为只读，是否取消只读属性后重命名？” |
| 隐藏/系统文件 | 检测属性 | 提示 | “这是隐藏/系统文件，确认要重命名吗？” |
| 网络路径断开 | `IOException` | 分类为网络错误 | “网络路径不可用，请检查连接。” |
| 磁盘已满 | `IOException` + HResult `0x80070070` | 分类为磁盘空间不足 | “磁盘空间不足。” |
| 文件系统错误 | 其他 `IOException` | 分类为未知文件系统错误 | “文件系统错误，请检查磁盘。” |

### 3.2 资源管理器集成边界

**检测机制（唯一）**：Shell COM 的 `ShellWindows` + `Document.SelectedItems()` + `item.Path`。
选中项路径**只能来自这里**。

**不采用 UI Automation 反推路径。** 理由来自一次真实失败：

- UIA 只能拿到「显示名」，必须先靠地址栏或窗口标题反推出目录，再 `Path.Combine` 拼路径。
  在默认隐藏扩展名的系统上 `Name` 是 `report` 而不是 `report.txt`，拼出的路径必然不存在
  —— 而「隐藏扩展名」正是本工具目标用户的默认状态。
- UIA 客户端会被失败的跨进程访问污染，之后 `FindAll` **静默返回空集合**。
  失败是沉默的，无法与「用户没有选中」区分。
- 逐元素读取跨进程属性，在轮询下会放大成每秒上万次跨进程调用。

| 边界情况 | 处理策略 |
|---|---|
| 资源管理器未打开 | `NoSelection`，提示「未检测到选中项」 |
| 资源管理器无选中项 | 同上。**必须与「读取失败」区分开** |
| 多窗口同时打开 | `GetForegroundWindow()` 与各窗口 `HWnd` 比对，取前台窗口的选中项；无匹配再兜底取第一个有选中项的窗口 |
| 多标签（Win11） | 前台 HWnd 可能对应标签宿主而非 `ShellWindow`。当前策略：只做 HWnd 直接比对 + 兜底，**不预先引入 UIA**；若实测失配，再考虑用 UIA 仅判断「哪个标签是活动的」，绝不用它读选中项 |
| 多选 | 取第一个，并提示「已选中 N 项，只处理第一个」 |
| 资源管理器以管理员运行 | Shell COM 可能拿不到 → `ReadFailed`，给出可操作提示 |
| Shell COM 初始化失败 | `ReadFailed`，提示「无法连接到资源管理器」 |
| COM 对象释放失败 | 忽略，不影响功能 |
| 读取耗时异常（网络路径挂起） | 记录耗时；超过 500ms 在状态栏提示「读取较慢，可能有网络路径窗口」；不引入后台线程 |

**返回值必须是三态**：

```csharp
abstract record SelectionResult;
record Found(string Path, int Count) : SelectionResult;   // 真实全路径
record NoSelection : SelectionResult;                     // 用户确实没选
record ReadFailed(string Reason) : SelectionResult;       // 读不出来
```

不要用 `string?` —— 它把「没选中」和「读失败」压成同一个 `null`，
而那正是上一版耗时最久、最难定位的一类问题。

**执行前重读（不变量）**：任何写操作（重命名 / 新建）在执行前必须重新读一次选中项，
用这次读到的路径落盘。界面上显示的路径只是「上一次读到的缓存」，不是操作依据。

**轮询刷新**：主线程定时读取，周期四挡（100 / 250 / 500 / 1000ms，默认 250）。

- 缓存 `Shell.Application` 实例，不要每 tick 重新创建（创建是这里最贵的一步）
- 只扫前台窗口；无匹配才全扫
- 窗口最小化或不可见时跳过 tick；**从最小化恢复时立即刷新一次**，不等下一 tick
- 只在路径变化时更新 UI（先比对再赋值，避免每 tick 触发一次布局）

### 3.3 全局热键边界

| 边界情况 | 处理策略 |
|---|---|
| 热键被其他程序占用 | `RegisterHotKey` 返回 false，提示用户自定义 |
| 热键注册失败 | 在设置中引导用户更换 |
| 用户自定义热键 | 提供设置界面，支持修改 |
| 窗口最小化时热键 | 保留，按快捷键时恢复窗口 |
| 退出时未注销 | 在 `App.OnExit` 中确保注销 |

### 3.4 存储边界

| 边界情况 | 处理策略 |
|---|---|
| 程序目录不可写 | 启动时弹窗，用户选择“仍然使用”或“退出” |
| settings.json 解析失败 | 返回默认值，不抛异常 |
| settings.json 保存失败 | 静默处理，不弹窗 |
| 日志目录创建失败 | 静默处理，不影响应用 |
| 日志文件写入失败 | 静默处理，不影响应用 |

### 3.5 窗口位置边界

| 边界情况 | 处理策略 |
|---|---|
| 记忆位置在当前显示器外 | 回退到屏幕中央 |
| 多显示器拔插 | 检测位置有效性，无效则回退 |
| 首次运行无记忆 | 屏幕中央 |

### 3.6 错误分类体系

```csharp
public enum RenameError
{
    None,
    SharingViolation,
    TargetExists,
    AccessDenied,
    InvalidName,
    PathTooLong,
    NetworkUnavailable,
    DiskFull,
    ReadOnly,
    HiddenOrSystem,
    ReparsePoint,
    Unknown
}
```

分类器逻辑：

```csharp
public static RenameError Classify(Exception ex)
{
    return ex switch
    {
        UnauthorizedAccessException => RenameError.AccessDenied,
        PathTooLongException => RenameError.PathTooLong,
        IOException io => ClassifyIOException(io),
        ArgumentException => RenameError.InvalidName,
        _ => RenameError.Unknown
    };
}

private static RenameError ClassifyIOException(IOException io)
{
    var hr = io.HResult;
    return hr switch
    {
        0x80070020 => RenameError.SharingViolation,
        0x800700B7 => RenameError.TargetExists,
        0x80070070 => RenameError.DiskFull,
        _ => RenameError.Unknown
    };
}
```

### 3.7 用户提示原则

1. 不把原始异常直接甩给用户
2. 告诉用户“发生了什么”
3. 告诉用户“能做什么”
4. 提供可操作的按钮：重试、取消、自动改名
5. 保留原始异常到日志
6. **所有面向用户的错误文案必须由单一函数产出。** 这是错误体验的地基，也是将来若要加回占用进程诊断时唯一的接入点。文案一旦散落到多个调用点，错误体验就会随之分叉。

---

## 四、项目文件树

```text
WarnFlip/
├── WarnFlip.csproj
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / MainWindow.xaml.cs
│
├── Core/
│   ├── RenameService.cs                # 重命名入口 + Request + Result
│   ├── RenameValidator.cs              # 名字合法性校验
│   └── RenameError.cs                  # 错误枚举 + 分类器 + 翻译器 + 上下文
│
├── Sources/
│   └── ExplorerSelectionSource.cs      # Shell COM 获取选中项（三态返回）
│
├── Platform/
│   ├── HotkeyManager.cs                # RegisterHotKey 封装
│   └── ShellInterop.cs                 # Shell COM + SHChangeNotify + P/Invoke
│
├── Storage/
│   ├── PathResolver.cs                 # 所有路径从 AppRoot 派生
│   ├── SettingsStore.cs                # settings.json 读写 + AppSettings
│   └── LogService.cs                   # 日志 + 7 天滚动
│
├── Localization/
│   └── LocalizationService.cs          # 清单解析 + 字典构建 + 切换
│
├── Themes/
│   ├── LightTheme.xaml                 # 浅色资源字典
│   └── DarkTheme.xaml                  # 深色资源字典
│
├── Views/
│   ├── HelpWindow.xaml / .cs           # 说明
│   ├── AboutWindow.xaml / .cs          # 关于
│   └── AdvancedSettingsWindow.xaml/.cs # 高级设置（轮询周期 + 主题）
│
├── Diagnostics/
│   └── ErrorSimulator.cs               # 仅 Debug 启用
│
├── Resources/
│   ├── Locales/
│   │   ├── languages.json          # 可用语言清单（代码/显示名/兜底）
│   │   ├── en.json
│   │   └── zh-CN.json
│   └── Icons/
│       ├── app.ico
│       └── tray.ico
│
├── LICENSE
├── README.md
├── .gitignore
└── .github/
    └── workflows/
        └── build.yml
```

**约 20 个文件。** 没有 `src/`，没有 `.sln`，没有测试项目。

---

## 五、关键技术决策

| 决策 | 选择 | 理由 |
|---|---|---|
| 重命名方式 | `File.Move` / `Directory.Move` | 不经过资源管理器 UI，不触发警告 |
| 获取选中项 | Shell COM（`ShellWindows` + `SelectedItems`） | 唯一权威来源，直接给真实全路径。UIA 只能拿显示名、需反推路径，在隐藏扩展名时必败，且失败是沉默的 |
| 操作目标 | 单向锁存 + 失焦降饱和 | 目标属于「工作状态」而非「焦点状态」，与输入框文字同生共死；任何自动复位都是一类 bug |
| 后缀应用 | 只写入、不提交 + 替换尾缀 | 没有提交点就没有不可逆损失；「再点一下就纠正」要求替换而非追加语义 |
| 轮询 | 主线程四挡 + 最小化跳过 | 常驻镜面需要刷新率；成本靠缓存 COM 实例、只扫前台窗口压低 |
| 语言切换 | 与主题共用「替换资源字典」 | 同一类问题同一套机制；避免两套实现半新半旧 |
| 热键注册 | `RegisterHotKey` | 标准 API，不钩键盘 |
| 热键绑定 | 置顶复选框 | 置顶 = 常驻待命 = 授权热键 |
| 最小化行为 | 保留热键 | 最小化 ≠ 取消授权 |
| 错误处理 | 分类 + 翻译分离 | 可测试、可 i18n |
| 占用提示 | 只说“被其他程序占用” | 不查进程名：查询成功路径窄、五种边界全是降级、且无法自动验证；是唯一不能测的模块 |
| i18n | JSON 文件 | VSCode 编辑友好，用户可编辑，运行时切换成本低 |
| 配置持久化 | JSON，存程序目录 | 绿色软件，零系统写入 |
| 日志 | 程序目录，7 天滚动 | 绿色软件，用户可见 |
| 主题 | 手动切换，DynamicResource | 不碰注册表，用户主动选择 |
| 发布 | 自包含，单文件夹 | 用户不需要装 .NET |
| 裁剪 | 不裁剪 | WPF 裁剪有坑 |
| 单文件 | 不单文件 | 符合绿色软件定位 |
| 依赖 | 零第三方 NuGet | 每引入一个依赖就接入一块会腐烂的东西；也是 GPLv3 的许可证卫生要求 |
| 协议 | GPLv3（or-later） | 防闭源、保继承：允许任何人接手与商用，但继任者必须继续开源；MIT 允许被闭源包走，与本项目定位冲突 |

---

## 六、编码规范

### 6.1 命名

| 类型 | 规范 | 示例 |
|---|---|---|
| 命名空间 | PascalCase | `WarnFlip.Core` |
| 类 | PascalCase | `RenameService` |
| 接口 | I + PascalCase | `IFileSource` |
| 方法 | PascalCase | `ClassifyException` |
| 私有字段 | _camelCase | `_currentPath` |
| 参数 | camelCase | `sourcePath` |
| 常量 | PascalCase | `MaxPathLength` |
| 枚举 | PascalCase（单数） | `RenameError` |

### 6.2 文件组织

- 一个文件一个类（除非是内部辅助类）
- 文件名与类名一致
- 错误枚举、分类器、翻译器合并在 `RenameError.cs`

### 6.3 异常处理

- 不吞异常（catch 后必须处理或记录）
- 不抛裸 `Exception`
- 所有面向用户的异常必须经过分类器
- 所有 catch 块必须有注释说明为什么 catch

### 6.4 注释

- 公共 API 必须有 XML 文档注释
- 复杂的边界处理必须有行内注释
- 不写“这是什么”，写“为什么这样”

---

## 七、VSCode + CLI 工作流

### 7.1 环境要求

- .NET 8 SDK
- VSCode
- C# Dev Kit 扩展（可选）

### 7.2 常用命令

```bash
# 运行
dotnet run

# 构建
dotnet build

# 发布（自包含）
dotnet publish -c Release -r win-x64 --self-contained true

# 添加依赖
dotnet add WarnFlip.csproj package <PackageName>

# 清理
dotnet clean
```

### 7.3 .csproj 配置

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>WarnFlip</RootNamespace>
    <AssemblyName>WarnFlip</AssemblyName>
    <ApplicationIcon>Resources\Icons\app.ico</ApplicationIcon>

    <!-- 自包含发布 -->
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>true</SelfContained>
    <PublishSingleFile>false</PublishSingleFile>
    <PublishTrimmed>false</PublishTrimmed>
    <PublishReadyToRun>true</PublishReadyToRun>
  </PropertyGroup>

  <ItemGroup>
    <None Update="Resources\Locales\en.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Resources\Locales\zh-CN.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Resources\Icons\app.ico">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="Resources\Icons\tray.ico">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
  </ItemGroup>
</Project>
```

### 7.4 .gitignore

```text
bin/
obj/
publish/
*.user
.vs/
.vscode/
```

---

## 八、开发优先级

```text
第一周：项目骨架 + 核心重命名 + Shell COM（三态）+ 操作目标锁存 + 热键 + 置顶
第二周：错误分类（单一文案出口）+ 创建空文件 + 后缀字典（只写入不提交）
第三周：轮询四挡 + 高级设置窗口 + i18n + 深色模式 + 设置持久化
第四周：说明/关于窗口 + 首次运行引导 + 日志 + 只读模式 + 单实例 + 窗口位置记忆
第五周：高 DPI 适配 + Win10/Win11 兼容测试（含多标签实机验证）+ 发布脚本 + winget 收录
```

**注意第一周的排序**：操作目标锁存必须在「后缀字典」之前完成，因为后缀标签写哪个框
完全依赖它。它是第二周那个功能的前置，不是可以后补的装饰。

**每一周的东西都可以独立测试，不依赖后续功能。**

---

## 九、发布规范

### 9.1 版本号

遵循语义化版本：`MAJOR.MINOR.PATCH`

### 9.2 发布形态

```text
WarnFlip-v1.0.0-win-x64/
├── RenameWarnFlip.exe
├── RenameWarnFlip.dll
├── [.NET 运行时文件...]
├── Resources/        （Locales / Help / About / Extensions）
├── LICENSE           （GPLv3 全文，必须随包）
└── NOTICE.md         （运行时许可说明，必须随包，Markdown 排版）
```

用户看到的是：一个文件夹，双击 exe 就能跑。不需要装任何东西。

### 9.3 发布命令

```bash
# 发布
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish

# 压缩
Compress-Archive -Path ./publish/* -DestinationPath WarnFlip-v1.0.0-win-x64.zip
```

压缩后约 61～67 MB（x64 约 67，x86 约 62，ARM64 约 63）。

发布时会自动做两件事（见 csproj 的 `RemoveCreatedumpFromPublish` 与 `None Update`）：

- `LICENSE` 与 `NOTICE.md` 被复制进包根目录；
- `createdump.exe` 被删除——它是 .NET 运行时的崩溃转储工具，普通用户用不到，留着只是多一个能写出转储文件的程序。

### 9.4 发布渠道

| 渠道 | 说明 |
|---|---|
| GitHub Releases | 主渠道，提供 zip |
| winget | 包管理器收录 |
| scoop | 包管理器收录 |

### 9.5 发布检查清单

- [ ] 所有功能手动测试通过
- [ ] 版本号已更新
- [ ] CHANGELOG 已更新
- [ ] 包内存在 `LICENSE` 与 `NOTICE.md`
- [ ] 包内没有 `createdump.exe`
- [ ] README 已更新
- [ ] 自包含发布包已构建
- [ ] 在干净的 Windows 环境测试
- [ ] 在 Windows 10 / 11 测试
- [ ] 中英文界面均正常
- [ ] 深色/浅色模式均正常
- [ ] 高 DPI 下界面正常
- [ ] 只读模式下弹窗正常
- [ ] 单实例正常
- [ ] 窗口位置记忆正常

---

## 十、贡献指南

### 10.1 关于测试

这个项目没有正式的单元测试。不是偷懒，是因为它 60% 以上的代码是 UI 交互、Shell COM、全局热键和文件系统边界，这些东西的测试成本远高于手动验证。

如果你想优化某个边界，直接 fork，改完在 PR 里附上“改前 / 改后”的复现步骤即可。不需要写测试用例，能复现、能修、能验证，就够了。

### 10.2 提交 PR 前

- 确保代码通过 `dotnet build`
- 新功能必须有手动测试记录
- 新错误类型必须同时更新分类器和翻译器
- 新增用户文案必须同步更新**所有**语言文件（`Resources/Locales/*.json`），并确认键名一致；新增一门语言还要在 `languages.json` 里登记

### 10.3 Commit 规范

```text
feat: 新增后缀字典功能
fix: 修复共享冲突错误分类错误
docs: 更新 README 安装说明
refactor: 重构错误翻译器
i18n: 补充中文文案
```

---

## 十一、i18n 配置

### 11.1 文件结构

```text
Resources/Locales/
├── languages.json    # 语言清单：可用语言、显示名、兜底语言
├── en.json
└── zh-CN.json
```

**语言清单是唯一入口，不靠枚举目录。** 目录里多出来的临时文件、备份文件不会变成语言；
界面上的显示顺序由清单声明，不由文件名排序决定。

```json
{
  "default": "en",
  "languages": [
    { "code": "zh-CN", "name": "简体中文" },
    { "code": "en", "name": "English" }
  ]
}
```

### 11.2 加载与切换

切换机制**与主题共用同一条路径**：把语言 JSON 转成资源字典挂进 `Application.Resources`，
XAML 用 `DynamicResource` 引用，换字典即整界面刷新。

```csharp
public static void Apply(string? culture)
{
    CurrentCulture = Resolve(culture);              // 精确 → 语言前缀 → 清单兜底
    var dictionary = BuildDictionary(CurrentCulture); // JSON → ResourceDictionary，键加 L_ 前缀
    var merged = Application.Current.Resources.MergedDictionaries;

    if (_current is not null) merged.Remove(_current);  // 先摘旧的，避免堆叠
    merged.Add(dictionary);
    _current = dictionary;
}
```

| 环节 | 规则 |
|---|---|
| 解析顺序 | 精确语言 → 语言前缀（`zh-Hans-CN` → `zh`）→ 清单 `default` |
| 条目过滤 | 清单里声明了但文件不存在的语言不会出现在界面上 |
| 缺键 | 退回键名本身，宁可露出一个明显的键名，也不静默显示空白 |
| 元数据 | 语言文件里以 `_` 开头的键不进入资源字典 |

### 11.3 XAML 绑定

```xml
<TextBlock Text="{DynamicResource L_RenameLabel}" />
```

**不用自定义 MarkupExtension。** `{loc:Loc Key}` 这类写法在换语言时不会自动刷新，
要刷新就得遍历可视化树重设绑定——必然出现半新半旧。`DynamicResource` + 换字典没有这个问题。

### 11.4 新增一门语言

1. 复制 `en.json` 为 `ja.json`，翻译键值（键名不要改）
2. 在 `languages.json` 里加一行 `{ "code": "ja", "name": "日本語" }`
3. 完成——代码不用动

代码侧取值统一走 `LocalizationService.Get("键名")`；带参数的用 `string.Format`。
错误文案的键由枚举名派生（`Err_SharingViolation`），新增错误类型自动有位置，不会漏翻译。

### 11.5 README 说明

```markdown
## 语言

语言文件在 `Resources/Locales/` 下，JSON 格式，清单是 `languages.json`。
想加第三种语言：复制 `en.json` 翻译，再在 `languages.json` 里加一行，PR。
```

**不写**“你可以改文案”，不写“改崩了怎么办”，不写“文件在哪”。高级用户自己会找到，小白用户不知道就不会碰。

---

## 十二、绿色软件存储

### 12.1 核心原则

```text
程序目录 = 一切
```

- 不写 `%AppData%`
- 不写 `%LocalAppData%`
- 不写注册表
- 不写 `Documents`
- 不写 `%TEMP%`（除非系统强制）

### 12.2 路径解析

```csharp
public static class PathResolver
{
    public static string AppRoot => AppContext.BaseDirectory;
    public static string SettingsPath => Path.Combine(AppRoot, "settings.json");
    public static string LogDirectory => Path.Combine(AppRoot, "logs");
    public static string LocalesDirectory => Path.Combine(AppRoot, "Resources", "Locales");
    public static string IconsDirectory => Path.Combine(AppRoot, "Resources", "Icons");

    public static bool IsWritable()
    {
        try
        {
            var testFile = Path.Combine(AppRoot, ".write_test");
            File.WriteAllText(testFile, "");
            File.Delete(testFile);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
```

### 12.3 只读模式

启动时检测 `IsWritable()`：

- 可写 → 正常模式
- 不可写 → 弹窗，用户选择“仍然使用”或“退出”

```text
┌─────────────────────────────────────────────────────────┐
│  RenameWarnFlip                                         │
├─────────────────────────────────────────────────────────┤
│                                                         │
│  当前目录不可写。                                        │
│                                                         │
│  程序设置和日志将不会被保存。                             │
│  如需保存设置，请将本程序移动到有写入权限的目录           │
│  （例如桌面或 D 盘）。                                   │
│                                                         │
│  [仍然使用]  [退出]                                      │
│                                                         │
└─────────────────────────────────────────────────────────┘
```

### 12.4 设置存储

```json
{
  "topmost": true,
  "darkMode": false,
  "hotkey": "Alt+/",
  "windowX": 100,
  "windowY": 100,
  "windowWidth": 560,
  "windowHeight": 220,
  "suffixes": [".cs", ".md", ".json", ".lua", ".yaml"]
}
```

### 12.5 日志

- 只记录错误，不记录操作
- 每天一个文件
- 保留最近 7 天
- 启动时清理过期日志
- 写日志失败不影响应用

---

## 十三、附录：错误文案对照表（其实没用上）

| 错误类型 | 中文 | 英文 |
|---|---|---|
| SharingViolation | 文件正被其他程序占用。请关闭相关程序后重试。 | The file is in use by another program. Please close it and try again. |
| TargetExists | 目标名字已被占用。请换一个名字。 | That name is already taken. Please choose another. |
| AccessDenied | 权限不足。请尝试以管理员身份运行，或换一个目录。 | Access denied. Try running as administrator or choose another location. |
| InvalidName | 文件名包含非法字符。 | The file name contains invalid characters. |
| PathTooLong | 路径过长。请缩短路径或文件名。 | The path is too long. Please shorten it. |
| NetworkUnavailable | 网络路径不可用。请检查连接。 | Network path unavailable. Check your connection. |
| DiskFull | 磁盘空间不足。 | Not enough disk space. |
| ReadOnly | 文件为只读。是否取消只读属性？ | The file is read-only. Remove the attribute? |
| HiddenOrSystem | 这是隐藏或系统文件。确认要重命名吗？ | This is a hidden or system file. Rename anyway? |
| ReparsePoint | 这是一个符号链接，重命名可能影响链接目标。 | This is a symbolic link. Renaming may affect the target. |
| Unknown | 操作失败。请重试或查看日志。 | Operation failed. Please retry or check the log. |

---

## 十四、最终交付

**代码量估算：**

| 模块 | 行数（不含 XAML） |
|---|---|
| Core（重命名 + 校验 + 错误） | 400～600 |
| Sources（Shell COM） | 80～120 |
| Platform（热键 + Shell 通知） | 150～250 |
| Storage（路径 + 设置 + 日志） | 200～300 |
| Localization（加载 + 扩展） | 100～150 |
| Views（说明 + 关于 + 高级设置，代码后置） | 200～300 |
| App + MainWindow 代码后置 | 300～450 |
| Diagnostics（Debug only） | 50～80 |
| **合计** | **约 1500～2250** |

加上 XAML（主窗口 + 说明 + 关于 + 高级设置 + 主题），总计约 **3100～4100 行**。

**发布形态：**

自包含单文件夹，约 60～80 MB，zip 后 30～40 MB。用户不需要装 .NET，解压即用，删文件夹即卸载。

**核心承诺：**

不碰注册表，不注入进程，不装驱动，零系统写入。

---

## 十五、决策记录

### D-001 移除文件占用进程诊断（2026-11-25）

**状态：** 已定
**影响章节：** 一、2.1、3.1、原 3.4（已删除，后续小节序号已上移）、四、五、八、十三、十四

**决定：** 不实现 Restart Manager 占用进程诊断。共享冲突仍然分类为 `SharingViolation`，只给通用提示，不查询也不枚举进程。

**理由：**

1. 期望值为负。信息只在“占用者是不可见进程”时才值钱，而这类恰好最查不到（内核锁、服务、无窗口进程）。原 §3.4 的五种边界**全部是降级策略**——一张全是“失败了怎么办”的功能表，说明失败概率高于成功。
2. 多数降级最终退回“通用提示”，也就是核心本来就要说的那句话，增量信息接近于零。
3. 它是全项目**唯一只能靠真机、多进程、特定权限验证**的模块，而本项目明确不做自动化测试（§10.1）。这等于把最大的不确定性放进最没有验证手段的地方。
4. 真实成本不是行数（约 150～250 行），而是新增的失败面：P/Invoke 会话、`RstrtMgr.dll` 缺失、权限不足、调用卡住、PID 映射失败、多进程、内核锁、安全软件拦截。

**保留：**

- `RenameError.SharingViolation` 枚举成员——“文件被占用”这个事实必须告诉用户；
- `HResult 0x80070020` 的分类逻辑（约 5 行纯函数，可测）；
- §十三 中不含 `{process}` 的通用文案。

**可逆性：** 将来若要加回，只需在“错误文案单一出口”（§3.7 第 6 条）处插入一次可选调用，属于加法而非重构。**前提是该不变量必须被遵守**——文案一旦散落到多个调用点，加回成本从 1 行变成一次重构。

### D-002 协议由 MIT 改为 GPLv3（2026-11-25）

**状态：** 已定
**影响章节：** 五、十四

**决定：** 采用 `GPL-3.0-or-later`（源文件首行可写 `SPDX-License-Identifier: GPL-3.0-or-later`）。

**理由：**

1. 原文头部写 GPLv3、§五 决策表写 MIT，自相矛盾，说明这个决定从未真正做过。
2. 本项目定位是“零风险、可验证、可被接手”。MIT 允许他人闭源再发布，与“防闭源、保继承”的定位直接冲突。
3. GPLv3 **不禁止商业使用**，只要求分发时提供源码并让接收者保有同样的自由。它最大化“能合法接手的池子”，同时挡住“闭源重发”。
4. 与 .NET / WPF 的许可关系要分两层看：GitHub 上的**源码**是 MIT，但**分发的二进制**适用微软的 .NET Library 许可（每次安装 .NET 都附带的 `LICENSE.txt`，开头是 `MICROSOFT SOFTWARE LICENSE TERMS`）。二进制不是 MIT。
5. 这层差异不构成障碍，原因是**它不是被并入本作品的代码**：运行时与 RenameWarnFlip 并列分发，GPLv3 §5 末段把这视为「聚合体」，两套许可各管各的。微软条款里的 Excluded License 一条只禁止把 .NET **源代码**置于 GPL 之下；我们分发的是目标代码、且未修改 .NET，不触发。
6. 由此产生两条分发义务：GPLv3 要求分发二进制时附许可文本；微软条款要求下游获得等价保护。两者都靠把 `LICENSE` 与 `NOTICE.md` 放进发布包满足（见 §9.2）。
7. 桌面应用不属于 User Product，无 §6 安装信息义务。

**连带影响：** 每引入一个第三方 NuGet 都必须检查许可证兼容性。这与“零第三方依赖”原则同向，属于白送的纪律。

### D-003 主题与 i18n 保留，不砍（2026-11-25）

**状态：** 已定
**影响章节：** 2.1、2.2、四

**决定：** 深/浅色主题与中英双语 i18n 保留。

**理由：** 二者虽不直接服务“重命名 / 同目录新建 / 常用后缀行”三个核心动作，但属于产品的完成度与可及性，成本可控（约 250 行 C# + 两套资源字典）。更关键的是**切换时机的成本不对称**：现在就把“所有文案进 JSON”“所有颜色走 DynamicResource”定为约束，新增控件是零成本；等界面长到几十个控件再回来改，是逐个返工。

### D-004 选中项检测改为 Shell COM，弃用 UI Automation（2026-11-25）

**状态：** 已定
**影响章节：** 3.2、四、五

**决定：** 选中项路径只从 Shell COM（`ShellWindows` + `Document.SelectedItems()` + `item.Path`）获取。
UI Automation 不得用于读取选中项。

**理由（来自一次真实的失败回滚）：**

1. UIA 只有「显示名」，必须靠地址栏 / 窗口标题反推目录再拼路径。**默认隐藏扩展名时得到的是 `report` 而非 `report.txt`，拼出的路径必然不存在**——而隐藏扩展名正是目标用户的默认状态。
2. UIA 客户端被失败的跨进程访问污染后，`FindAll` **静默返回空集合**：失败不抛错，无法与「用户没选中」区分。这是最坏的一类失败。
3. 逐元素跨进程属性读取，在轮询下放大为每秒上万次调用，必然卡顿并反过来加剧第 2 条。

**保留 / 禁止：**

- UIA **可以**用来回答「哪个窗口 / 哪个标签是活动的」这类布尔判断；
- UIA **绝不可以**用来读文件列表或选中项；
- 三态返回（`Found` / `NoSelection` / `ReadFailed`）替代 `string?`。

### D-005 操作目标单向锁存，失焦与最小化不解耦（2026-11-25）

**状态：** 已定
**影响章节：** 2.2、2.3、五

**决定：** 「当前操作目标」（重命名 / 新建）由用户显式建立，建立后**永不自动回退**；
窗口失焦、最小化、选中项变化都不复位。只有重启应用才回到「无目标」。

**理由：**

1. **目标与输入框文字属于同一层状态。** 文字本来就不会因为失焦而清空；只留文字不留目标，逻辑上不自洽——「状态莫名消失」这一整类 bug 都长在这种不自洽里。
2. 本窗口是常驻置顶的，**失焦是常态而非例外**。若失焦即清目标，用户每切一次资源管理器就要重新点一次输入框，等于在热路径上收费。
3. 单向锁存把状态机压成一条边，写不出错、也不会闪。

**配套（必须一起实现）：**

- 视觉层解耦：非活动窗口高亮降饱和（约 40%），逻辑目标不变——否则常驻窗口会「视觉撒谎」并长期制造噪音
- 从最小化恢复时立即刷新一次选中项，不等下一 tick
- 「无目标」态只在启动后到第一次触碰输入区之间存在；此时标题栏提示 + 后缀行禁用，**不默认执行任何一条**

### D-006 后缀标签只写入、不提交，替换尾缀（2026-11-25）

**状态：** 已定
**影响章节：** 2.2、2.3、五

**决定：** 点击后缀标签只把文本写进「当前目标」的输入框，**不提交**。提交只发生在
回车或点对应按钮。写入采用「替换尾缀」而非「追加」。

**理由：**

1. **没有提交点就没有不可逆损失。** 误点只是输入框里多了两个字，看得见、改得掉。
2. 原文 §2.2 曾写成「点击 → 执行重命名 / 创建空文件」，并附一条三分支优先级阶梯
   （重命名框有内容 / 新建框有内容 / 都为空）。那是「同一点击按隐藏状态走不同行为」，
   且三条路径在视觉上无差别——必须改掉。
3. 「点错了再点一下就纠正」这条体验要求，直接推出**必须是替换语义**：`Main.md` 再点 `.cs`
   要得到 `Main.cs`，不是 `Main.md.cs`。
4. 不使用 `Path.GetFileNameWithoutExtension()`：它把 `.gitignore` 当成完整主名，会拼出
   `.gitignore.gitignore`。改用「最后一个点、且点不在首位」的字符串规则。

**约束：** 后缀列表不预置任何条目；`[+]` 不强制补点（`Makefile` 这类无扩展名条目合法）；
校验复用与重命名同一份 `RenameValidator`；去重不区分大小写。

### D-007 轮询保留四挡，成本靠实现压低（2026-11-25）

**状态：** 已定
**影响章节：** 2.2、3.2、五

**决定：** 保留选中项轮询，保留 100 / 250 / 500 / 1000ms 四挡，放在高级设置；
不做「删掉轮询改纯按需读取」。

**理由：**

1. 产品形态是**常驻镜面**（置顶小窗，边选边看），镜面必然需要刷新率。之前考虑过「按需读取」，
   那是「按需工具」形态的答案，与当前形态不符。
2. **轮询是放大器，不是病原体。** 上一版卡顿的根源是 UIA 的成本模型（整树扫描 × 逐元素
   跨进程读），换到 Shell COM 后单次读取约 1–10ms，四挡都负担得起。
3. 旋钮在这个形态下是正当的：它改变的是「可感知的新鲜度」，不是内部实现细节。

**必须配套的四条（否则 100ms 挡会变成负担）：**

- 缓存 `Shell.Application` 实例，不每 tick 重建
- 只扫前台窗口，无匹配才全扫
- 最小化 / 不可见时跳过 tick；恢复时立即刷新一次
- 只在路径变化时更新 UI

**已知残留风险：** 某个资源管理器窗口停在已断开的网络路径上时，COM 调用可能阻塞数秒，
且发生在 UI 线程。100ms 挡下触发频次是 250ms 挡的 10 倍。当前策略是「接受 + 记录耗时 +
状态栏提示」，**不引入后台线程**；若实际出现卡死再升级，改动限制在一个类内。

（完）