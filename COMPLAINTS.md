# 抱怨合集

> 这是"为什么要有这个工具"的原始证据：不同语言的用户在公开论坛里问同一件事。
> **原文照录（标题即原话），每一条都附出处。**
>
> 收录标准：公开可访问；问题确实是"改扩展名时要确认一次"，或者"新建菜单里没有我要的格式"。
> 按问题分组，组内按语言排。不求穷尽，只求每一条都能点回原帖。

---

## 一、改扩展名时，那个"可能无法使用"的确认弹窗

### English

- "Disable warning when changing the file extension" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/3842313/disable-warning-when-changing-the-file-extension)
- "Changing a file's extension: disabling the \"If you change a file name extension, the file may become unusable...\" warning" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/3788615/changing-a-files-extension-disabling-the-if-you-ch)
- "Windows explorer extension change warning" — [Microsoft Q&A](https://learn.microsoft.com/en-nz/answers/questions/4323160/windows-explorer-extension-change-warning)
- "disable file name extension warning" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/2424527/disable-file-name-extension-warning)

### 日本語

- 「拡張子を変更する際の警告を出さないようにしたい」 — [Microsoft Q&A](https://learn.microsoft.com/ja-jp/answers/questions/2533002/question-2533002)
- 「「拡張子を変更すると、ファイルが使えなくなる可能性があります」を表示させないようにしたい」 — [Microsoft Q&A](https://learn.microsoft.com/ja-jp/answers/questions/2688258/question-2688258)

### 简体中文

- 「后缀名修改弹窗问题」 — [Microsoft Q&A](https://learn.microsoft.com/zh-cn/answers/questions/3717622/question-3717622)
- 「[经验求助] 如何关闭修改文件后缀名的确认提示」 — [吾爱破解](https://www.52pojie.cn/thread-2048412-1-3.html)

### Deutsch

- "Wenn sie die Dateinamenerweiterung ändern, blah, blah..." — [Microsoft Q&A](https://learn.microsoft.com/de-ch/answers/questions/2635125/wenn-sie-die-dateinamenerweiterung-ndern-blah-blah)
- "Textdokument erstellen!" — [ComputerBase Forum](https://www.computerbase.de/forum/threads/textdokument-erstellen.181886/)

### Français

- "Impossible de convertir le bloc note en .html" — [jeuxvideo.com](https://m.jeuxvideo.com/forums/42-47-69786886-1-0-1-0-impossible-de-convertir-le-bloc-note-en-html.htm)
- "Renommer" — [PC Astuces](https://forum.pcastuces.com/renommer-f1s190867.htm)

### Português

- "Como eliminar o diálogo Extensão Aviso de Mudança do Arquivo" — [ptcomputador](http://ptcomputador.com/Software/file-extension-types/129889.html)

### Русский

- "[решено] Вы действительно хотите изменить расширение?" — [forum.oszone.net](http://forum.oszone.net/post-1017831.html)

---

## 二、"新建"菜单里没有我要的格式

### English

- "How do I make a new file with my own extension in windows 11" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/4047293/how-do-i-make-a-new-file-with-my-own-extension-in)
- "Edit filetypes in File Explorer Context Menu (right-click > New > Filetypes)" — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/3833108/edit-filetypes-in-file-explorer-context-menu-(righ)
- "Right-click old menu - options under \"New\" missing after recent windows update." — [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/3913763/right-click-old-menu-options-under-new-missing-aft)

### 简体中文

- 「Windows 11如何向文件资源管理器右键新建菜单添加新文件类型？」 — [火山引擎社区](https://www.volcengine.com/article/3109562)
- 「Win10右键新建怎么添加文件类型?右键新建加自定义类型的方法」 — [老毛桃](https://www.laomaotao.net/more/2026/1116/17826.html)

### 日本語

- 「Windows 10の「新規作成」コンテキストメニューに項目を追加する方法」 — [php.cn](https://global.php.cn/ja/faq/1797021292.html)

### Français

- 「Comment ajouter des éléments au menu contextuel «Nouveau» dans l'explorateur de fichiers de Windows 10 ?」 — [Microsoft Q&A](https://learn.microsoft.com/fr-fr/answers/questions/4301573/comment-ajouter-des-l-ments-au-menu-contextuel-nou)

### Español

- "Personalizar el menú contextual Nuevo en Windows 10" — [NinjaOne](https://www.ninjaone.com/es/blog/menu-contextual-nuevo-windows-10/)

### 한국어

- 「Windows 10에서 '새로 만들기' 상황에 맞는 메뉴에 항목을 추가하는 방법」 — [php.cn](https://global.php.cn/ko/faq/1797021292.html)

---

---

## 三、微软这边：没有开关

那个英文长帖是 2009 年开的，页面上挂着 19 条回答。微软自己的 Q&A 还标了一行字：

> **Same question (100+)**

同一个问题，一百多个人开过帖。

微软支持工程师给出的方案，是把扩展名藏起来：

> "The simplest way to fix this issue is to make the file extensions hidden.
> … Check the option **Hide extensions for known file types**."
> —— Ken, Microsoft Answers Support Engineer

提问者的回应：

> "How do you manage to come up with that as a solution? This message has been bugging me too, for years even."

而围绕"改注册表就能关掉"的传言，提问者自己在帖子开头加了一段：

> "Changing HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System\ConsentPromptBehaviorAdmin to '0' **DOES NOT SOLVE THE PROBLEM**.
> This just disables UAC; Windows will still ask for confirmation when you change a file extension"

另一位用户把两个键都改了，并做了对照：

> "I set both the ConsentPromptBehaviorUser and ConsentPromptBehaviorAdmin to '0' and rebooted the computer.
> … the changes completely removed the UAC prompts for administrative tasks …,
> **but it did not remove the confirmation dialogue window when I tried to rename a file extension**."

另一个帖子里，回答开头的第一句更短：

> "Directly, there is no way to do this!"

**出处：**

- [Changing a file's extension: disabling the "If you change a file name extension, the file may become unusable..." warning](https://learn.microsoft.com/en-us/answers/questions/2437521/changing-a-files-extension-disabling-the-if-you-ch)（"Same question (100+)"、工程师回答、两段注册表实测都在这一帖）
- [Disable warning when changing the file extension](https://learn.microsoft.com/en-us/answers/questions/3842313/disable-warning-when-changing-the-file-extension)
- [Another thread, 2021: "is there a registry key to get rid of it now?"](https://learn.microsoft.com/en-us/answers/questions/3788615/changing-a-files-extension-disabling-the-if-you-ch)

### 同じ話が日本語でも出ている

日本語のスレッド（2015 年）には **同じ質問 (10+)** と出ている。

質問：

> 「エクスプローラーでファイルの拡張子を変更するときに確認ダイアログが表示されますが、
> 今まで誤操作を除いていいえを押したことはなく、今後も押すことはないので表示しないように出来ませんでしょうか。」

回答の一つは一文だけ：

> 「・その様なことはできないでしょうね。」

質問者が最後に採用したのは、Explorer をやめる案だった：

> 「秀丸ファイラーClassicならできるのですね。
> オプションの安全操作、確認メッセージから 名前の変更で拡張子変更の警告を表示 をオフにすることで、表示されなくなりました。」

—— [Microsoft Q&A（日本語）](https://learn.microsoft.com/ja-jp/answers/questions/2688258/question-2688258)

### 简体中文的帖子里，答案更直接

2020 年的一个帖子，提问者自称 Windows 开发人员，**相同问题 (10+)**。

> 「我是一名Windows端的开发人员，经常需要修改文件后缀名，但修改时都会遇到下图的警告弹窗。怎么样关闭这个弹窗，如果无法关闭的话就糟糕了。」

被采纳的答案：

> 「这个弹窗暂时没有办法消除，这是为了防止普通用户误操作改不回来。
> 如果您是专业性比较强的用户，您可以打开 cmd，使用 rename 命令来修改后缀名，这个没有警告」

提问者的回应：

> 「批量改后缀名我自己已可以实现，但是如果单一文件后缀名修改还需要用的cmd了话感觉还是一样的麻烦。」

—— [Microsoft Q&A（简体中文）](https://learn.microsoft.com/zh-cn/answers/questions/3717622/question-3717622)

---

## 四、别人最后都怎么绕开的

把上面这些帖子读完，能用的办法就那么几种。每一种都有一个代价，而且代价都落在同一处：**它不让你在资源管理器里就地做完。**

| 办法 | 代价 | 出处 |
|---|---|---|
| 把扩展名藏起来 | 警告没消失，只是你看不见扩展名了，改的时候更容易出错 | 微软支持工程师的回答 |
| 改 `ConsentPromptBehavior*` | **只关掉了 UAC**，弹窗还在（两人实测） | 英文长帖 |
| 改用第三方文件管理器 | 要换掉资源管理器本身 | 日文帖（秀丸ファイラー） |
| 改用命令行 `rename` | 单个文件反而更麻烦 | 简体中文帖 |
| 用 AutoHotkey 之类的脚本新建文件 | 要装脚本运行时，还要自己写 | [AutoHotkey 论坛](https://www.autohotkey.com/board/topic/62288-how-to-create-a-new-file-in-active-window/) |
| 往注册表里加"新建"项 | 每加一种格式就改一次注册表 | [NinjaOne](https://www.ninjaone.com/blog/add-or-remove-default-new-context-menu-items-in-windows/) |

这些办法里，没有一条是"在资源管理器里就地完成，并且不碰系统"的。

---

## 五、为什么"新建"菜单不是"新建任意文件"

「新建」列出的不是"你能想到的任何格式"，而是**注册表里登记过的类型**。

O'Reilly 的《Windows XP Annoyances》里对该项的说明是：

> "Defines whether the file type will appear on Explorer's New menu"

要让它出现，得先注册；要注册，就得写注册表。所以"新建一个 `.md`"和"新建一个 `.bbl`"是两件事：前者碰巧有人注册过，后者没人注册，菜单里就没有。

这也是那个英文帖子标题的由来：

> "How do I make a new file with my own extension in windows 11"

—— [Microsoft Q&A](https://learn.microsoft.com/en-us/answers/questions/4047293/how-do-i-make-a-new-file-with-my-own-extension-in)

---
## 说明

- 以上是**标题级**引用：多数论坛帖的正文无法在不登录的情况下完整取得，标题本身即是提问者自己写的那句话。
- 链接若失效，可在 [Internet Archive](https://web.archive.org/) 按 URL 检索。
- 这份列表最初出现在 README 开头，2026-11-27 移到此处。