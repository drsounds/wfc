# WFC

[![CI](https://github.com/drsounds/wfc/actions/workflows/ci.yml/badge.svg)](https://github.com/drsounds/wfc/actions/workflows/ci.yml)
[![Documentation](https://github.com/drsounds/wfc/actions/workflows/pages.yml/badge.svg)](https://drsounds.github.io/wfc/)
[![NuGet version](https://img.shields.io/nuget/v/DrSounds.WFC?logo=nuget)](https://www.nuget.org/packages/DrSounds.WFC)
[![NuGet downloads](https://img.shields.io/nuget/dt/DrSounds.WFC?logo=nuget)](https://www.nuget.org/packages/DrSounds.WFC)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D4)](#requirements-and-running-the-example)
[![License: MIT](https://img.shields.io/github/license/drsounds/wfc)](https://github.com/drsounds/wfc/blob/HEAD/LICENSE.txt)

WFC is a WinForms document/view library inspired by MFC. It provides
document templates, tabbed or MDI frames, binary serialization, and notifications
between views of a document.

![The WFC example app on Windows, with standard, edit, and view toolbars and the Customize dialog above two MDI documents](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/example-app.png)

## Purpose

WFC is for new .NET applications as well as for porting old ones.

### New applications

MFC gave desktop applications a structure to start from, and much of that
convenience was lost in the .NET era. Windows Forms has controls and dialogs,
but leaves it to each application to connect its documents, windows, menus, and
files. Other desktop frameworks still help with this: wxWidgets has a
document/view framework, and Qt has model/view classes and actions that menus
and toolbars share.

WFC brings this to modern .NET. You write a document and a view, and get:

- New, Open, Save, and Save As, with questions about unsaved changes;
- tabs, MDI windows, or one document at a time, and printing with preview;
- commands that are handled in one place, and that keep menus, toolbars, and
  shortcuts up to date;
- toolbars that users can dock, float, and customize;
- windows, menus, toolbars, views, and dialogs that you edit in the Windows Forms
  designer.

You do not need to know MFC. Start with the
[tutorial](#tutorial-create-a-text-document).

### Porting MFC applications

Another main goal of WFC is to make it easier to port legacy C++ MFC
applications to C#. Windows Forms covers controls and dialogs, but parts of MFC
never made it to .NET, such as the Document/View architecture of `CDocument` and
`CView`. Without a replacement, moving to .NET meant rebuilding those parts by
hand, which has perhaps made many developers stay on an API from 1992 for longer
than they wanted. WFC provides those missing parts as C# classes that work the
way MFC developers expect.

To port an application, or to have a coding agent do it, follow the
[agent guide for porting from MFC](https://github.com/drsounds/wfc/blob/HEAD/docs/mfc-porting-guide.md).

**Disclaimer:** WFC is not affiliated with, sponsored by, or endorsed by Microsoft.
Microsoft, Windows, and MFC are trademarks of Microsoft.

## Roadmap

✅ done · 🔜 planned · 💡 idea

**Available now**

- ✅ 📄 Document/View framework: documents, views, and document templates (`CDocument`, `CView`, `CDocTemplate`)
- ✅ 🪟 MDI child windows, tabs, or one document at a time (`CMDIFrameWnd`, `CMDIChildWnd`, SDI with `CFrameWnd`)
- ✅ 🎨 Menus and toolbars in the Windows Forms designer, with a command for each item
- ✅ 📝 Form views, scroll views, and dialogs with data exchange (`CFormView`, `CScrollView`, `CDialog`)
- ✅ 🧰 Customizable rebars and toolbars that dock, float, and remember their layout (`CReBar`, `CToolBar`)
- ✅ 🖱️ A toolbox with the tools of each document type or view, as columns, a list, or a toolbar
- ✅ 📌 Dockable panes with tabs, floating windows, and auto hide (`CDockablePane`)
- ✅ 🎞️ Animations with transitions and keyframes (`CAnimationController`, `CKeyFrame`)
- ✅ 🖌️ Themes for menus, toolbars, and panes in the look of Office, Visual Studio, and Windows (`CMFCVisualManager`)
- ✅ 🎨 Skins: the user chooses a tint and an accent for any theme
- ✅ 🖼️ Title bar and window borders in the colors of the theme, with rounded corners, as in Office and Visual Studio
- ✅ 🌫️ Menus that fade in and out, as in Office (`CMFCPopupMenu::SetAnimationType`)
- ✅ 🎛️ Command routing with enums, for menus, toolbars, and shortcuts (`ON_COMMAND`, `ON_UPDATE_COMMAND_UI`)
- ✅ 💾 Binary serialization for loading and saving documents, also in the file format of MFC (`CArchive`)
- ✅ 🖨️ Print, Print Preview, and Print Setup
- ✅ 👀 Several windows for one document, with **Window > New Window**
- ✅ 📊 Status bar with command descriptions and indicators (`CStatusBar`)
- ✅ 🗂️ A menu for each document type, and accelerators without menu items
- ✅ 📂 Files from the command line, drag and drop, and Windows Explorer (`CCommandLineInfo`, `RegisterShellFileTypes`)
- ✅ 🧩 Plugins from .dll files, with features, concepts, services, and a Preferences dialog
- ✅ 🤖 [Porting guide](https://github.com/drsounds/wfc/blob/HEAD/docs/mfc-porting-guide.md) for developers and coding agents

**Next**

- 🔜 🕘 Recent files in the **File** menu (`CRecentFileList`)

**Later**

- 💡 🎀 Ribbon (`CMFCRibbonBar`)
- 💡 🎀 Linux and macOS support through LibreForms, a cross-platform WinForms fork or Mono's WinForms implementation
- 💡 🎀 Multi GUI backends, abstract the framework to allow for different GUI toolkits, such as Avalonia or Uno Platform and event TUI backends for console applications.

Is something missing that your MFC application needs?
[Open an issue](https://github.com/drsounds/wfc/issues).

## Requirements and running the example

- Windows and the .NET 10 SDK with Windows Forms support.
- Visual Studio with the .NET desktop development workload, or the .NET CLI.

From the repository root, build and run the included example:

```shell
dotnet build WFC.slnx
dotnet run --project WFC.Example/WFC.Example.csproj --framework net10.0-windows
```

The application asks for a document type when it starts. Choose the example
document, and type some text. Use **File > Save** to save it and **File > Open** to load it
again. The example uses MDI child windows: create multiple documents and use
the **Window** menu to switch between or arrange them. An asterisk in a window
title indicates unsaved changes. The **Contact** document type shows a form view,
and **Animation** an animated rectangle. The example also supports Undo, Redo, Cut,
Copy, Paste, Print, and Print Preview.

### macOS and Linux (preview)

Microsoft's Windows Forms only runs on Windows. On macOS and Linux, WFC uses
[Majorsilence.Forms](https://github.com/majorsilence/Majorsilence.Forms), a
beta library with the same programming model and an MIT license. The Windows
version of WFC does not use it.

Run the example with the .NET 10 SDK:

```shell
dotnet run --project WFC.Example --framework net10.0
```

To build your own application for macOS and Linux, target `net10.0`, reference
`Majorsilence.Forms.Avalonia`, and import `Majorsilence.Forms` instead of
`System.Windows.Forms`. [WFC.Example.csproj](WFC.Example/WFC.Example.csproj)
builds one source for both. Copy
[ComponentResourceManager.cs](WFC.Example/ComponentResourceManager.cs) too if
your forms have images from the designer.

What is different there:

- The Windows Forms designer needs Windows. Its files do run on macOS and Linux
  if they do not spell out `System.Windows.Forms`.
- `RegisterShellFileTypes` does nothing. Declare document types in the
  application bundle or the `.desktop` file.
- A floating toolbar docks when you drag its grip, not its caption.
- A floating pane docks when you drag the caption inside its window.
- Print Setup is a dialog of Majorsilence.Forms.
- Themes do not change the selected item in the menu bar, check marks, and
  separators.
- `UseThemedFrame` only changes colors, and only if Majorsilence.Forms draws the title bar.
- The menu bar is in the window, also on macOS.
- Menus do not fade in and out.
- A command line argument with a slash can be a path, so prefer `-p` to `/p`.

## Tutorial: create a text document

Create a Windows Forms project targeting `net10.0-windows` and install the
`DrSounds.WFC` NuGet package, or add a project reference to
`WFC/WFC.csproj`. The following snippets use implicit usings, as
enabled in the example project. The complete working version is in
[WFC.Example](https://github.com/drsounds/wfc/tree/HEAD/WFC.Example).

### 1. Define and serialize the document

```csharp
using DrSounds.WFC;

public class TextDocument : WFCDocument
{
    public string Content { get; set; } = string.Empty;

    public override void Serialize(WFCArchive archive)
    {
        string content = Content;
        archive.Serialize(ref content);
        if (archive.IsLoading)
            Content = content;
    }
}
```

`Serialize` is used for both saving and loading. Serialize fields in the same
order in both modes; assign loaded values back to the document. The archive
supports numbers, `bool`, non-null `string` values, `Point`, `Size`, and `Rectangle`,
lists with `SerializeList`, and references to objects with `SerializeObject`.
The format is binary, not plain text. If you change it, account for existing
files (for example, by storing a format version). For another format, such as XML, use
`archive.BaseStream`.

To open and save the files of an MFC application, set `ArchiveFormat` of the template to
`WFCArchiveFormat.MfcUnicode` or `MfcAnsi`, and serialize the same values in the same order
as the C++ code. The
[porting guide](https://github.com/drsounds/wfc/blob/HEAD/docs/mfc-porting-guide.md#files-of-the-old-application)
has the details.

### 2. Add a view

```csharp
using DrSounds.WFC;

public class TextView : WFCView
{
    private readonly TextBox textBox = new()
    {
        Multiline = true,
        AcceptsReturn = true,
        Dock = DockStyle.Fill
    };
    private bool updating;

    public TextView()
    {
        Controls.Add(textBox);
        textBox.TextChanged += (_, _) =>
        {
            if (updating || Document is not TextDocument document)
                return;

            document.Content = textBox.Text;
            document.SetModified();
            document.UpdateAllViews(this);
        };
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        RefreshContent();
    }

    public override void OnUpdate(WFCDocument document, object? hint)
    {
        if (ReferenceEquals(Document, document))
            RefreshContent();
    }

    private void RefreshContent()
    {
        if (Document is not TextDocument document)
            return;

        updating = true;
        textBox.Text = document.Content;
        updating = false;
    }
}
```

The template attaches the document to the view. After an edit, mark the
document modified and notify other views; passing `this` excludes the sender.
The guard prevents a refresh from being mistaken for a user edit.

### View commands and printing

The frame routes edit commands to the active document's `WFCView`. Override
`CanUndo`, `CanRedo`, `CanCut`, `CanCopy`, and `CanPaste` and the corresponding
`Undo`, `Redo`, `Cut`, `Copy`, and `Paste` methods to expose the operations
your view supports. The default implementations disable these commands.
The view is responsible for updating the document and notifying other views
when an operation changes its contents.

To support Print and Print Preview, override `CanPrint` and
`CreatePrintDocument`. Return a new `System.Drawing.Printing.PrintDocument`
configured with the view's `PrintPage` handler; set `HasMorePages` when
additional pages remain and reset pagination in `BeginPrint`. The frame disposes
the returned document after printing or previewing it. Both commands use the
same rendering implementation. **Print Setup** lets the user choose the printer, paper,
and orientation, which the frame applies to later print jobs and keeps in
`WFCApp.PageSettings`; the margins remain those of your document. See `ExampleView` for an implementation.

### 3. Register the template and start the application

```csharp
using DrSounds.WFC;

public class TextApp : WFCApp
{
    public override bool InitInstance()
    {
        AddDocTemplate(new WFCMultiDocTemplate<TextDocument, TextView>
        {
            Icon = SystemIcons.Application,
            Title = "Text document",
            Description = "A simple text document",
            FileExtension = ".wfc"
        });
        return true;
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        new TextApp().Run();
    }
}
```

Register each document type in `InitInstance`; returning `false` prevents the
frame from starting. A multi-document template permits multiple documents. A
`WFCSingleDocTemplate<TextDocument, TextView>` instead replaces the existing
document for that template, prompting about unsaved changes first. Both types
use parameterless constructors by default; set `DocumentFactory` or
`ViewFactory` when construction needs dependencies. `FileExtension` defaults
to `.wfc` and must contain only letters and digits after the optional dot.

Documents open in tabs by default. Set `DocumentMode` in `InitInstance` before
returning to change this, or set it on a frame that you
[design yourself](#design-the-main-window):

| `WFCDocumentMode` | MFC | Documents |
| --- | --- | --- |
| `Tabbed` | | Each document has a tab |
| `Mdi` | `CMDIFrameWnd` | Each document has a child window. `UseMdi = true` does the same |
| `Sdi` | `CFrameWnd` | One document at a time |

With `Sdi`, **File > New** and **File > Open** replace the document after asking to
save changes. If the application has one document type, the frame starts with a
new document. In all modes, **File > New** only asks for a type if there are several.

With tabs and MDI, new documents are numbered, such as *Text document1*. Override
`SetDefaultTitle` of the template to change this. A document from a file has the name that
Windows Explorer shows, with or without the extension.

With MDI, the Window menu lists
open children and provides cascade, tile, and arrange-icons commands. **New Window**
opens another view of the active document, and only closing the last one asks to save.
Child windows have the `Icon` of the template. Closing
a document or the frame prompts to save modified documents; cancelling keeps
the affected windows open. File, edit, and print commands act on the active
document. The same template types work in both modes.

To work with documents from code, call
`NewDocument`, `OpenDocument`, and `CloseDocument` of the frame once it is
shown. `OpenDocument` chooses the template by the file extension, and activates
a file that is already open.

### Open files from Windows

End `InitInstance` with this code to open the file on the command line, or a new
document if there is none:

```csharp
EnableShellOpen();
RegisterShellFileTypes(true);

WFCCommandLineInfo commandLine = new();
ParseCommandLine(commandLine);
return ProcessShellCommand(commandLine);
```

- `RegisterShellFileTypes` makes Windows Explorer open the files of all templates with
  the application, for the current user. It uses the `FileExtension`, `Title`, and
  `Icon` of the template. With `true`, Explorer can also print them. An extension that
  belongs to another application stays with it, and `UnregisterShellFileTypes` undoes
  the registration.
- To register only some document types, call `RegisterShellFileType()` of their templates
  instead, for example when the user agrees to it. `UnregisterShellFileType()` removes one,
  and `IsShellFileTypeRegistered()` tells whether Windows has it for this application.
  `FileTypeName` is the name in Explorer if it is not the `Title`, and `ContentType` the
  MIME type:

  ```csharp
  WFCDocTemplate drawing = new WFCMultiDocTemplate<DrawingDocument, DrawingView>
  {
      Icon = drawingIcon,
      Title = "Drawing",
      Description = "A drawing",
      FileExtension = ".drawing",
      FileTypeName = "Contoso Drawing",
      ContentType = "application/x-contoso-drawing"
  };
  AddDocTemplate(drawing);
  drawing.RegisterShellFileType();
  ```
- `EnableShellOpen` makes Explorer open files in the application that is already
  running. Call it before `RegisterShellFileTypes`.
- `/p file` and `/pt file printer` print a file and exit. Derive from
  `WFCCommandLineInfo` for arguments of your own.

To open files that the user drops on the window, call `DragAcceptFiles()` in the
constructor of the frame.

### Design the main window

`WFCFrame` has a standard menu and toolbar, so an application works without a
frame of its own. To change them, use a frame that you open in the Windows Forms
designer. No Visual Studio extension is needed.

![The example frame in the application, with the menu and toolbars from the designer](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/designed-frame.png)

The [templates](https://github.com/drsounds/wfc/tree/HEAD/templates) contain a frame
with the whole standard menu and toolbar as ordinary controls, as a starting point:

```shell
dotnet new wfc-app --name MyApp --mode Tabbed   # or Mdi, or Sdi
dotnet new wfc-frame --name MainFrame           # in an existing project
```

You can then remove, move, rename, and add menu items, toolbars, and buttons as in
any Windows Forms application. Three things are specific to WFC:

- **CommandId.** A `WFCCommandProvider` on the frame adds this property to all menu
  items and toolbar buttons. Choose a command from the list, and WFC executes,
  enables, and checks the item. An item without a command is an ordinary item, with a
  `Click` event. To list your own commands, put `[WFCCommands]` on their enum and
  build the project.
- **UseStandardBars** of the frame is `False`, because the frame has bars of its own.
  Windows Forms always locks menus and toolbars that a form inherits, so the standard
  ones cannot be edited in place.
- **Toolbars** that users can dock, float, and customize are `WFCToolBarCtrl` controls.
  Set `Dock` to choose the side, and `StartsRow` to `False` to continue the row of the
  previous toolbar. An ordinary `ToolStrip` stays where you put it.

**View > Toolbars** is a menu item with the command `WFCCommand.ViewToolBars`, which
fills its submenu. `WFCCommand.ViewToolBar` is a single item that shows and hides the main
toolbar, as in MFC. The `Text` of the frame is the name of the application; WFC adds the
title of the document. Set `PrefixTitle` to `False` to show the name of the application first.

To make an existing form the main window, change its base class to `WFCFrame`, set
`UseStandardBars` to `False` if it has a menu, add a `WFCCommandProvider`, and return
the form from `CreateFrame`:

```csharp
protected override WFCFrame CreateFrame() => new MainFrame { App = this };
```

If you rename or remove a toolbar or a command later, the toolbars that users have
customized keep what still exists.

### Design views and dialogs

| MFC | WFC | |
| --- | --- | --- |
| `CFormView` | `WFCFormView` | A view that you design like a form |
| `CFormView` | `WFCFormView<TForm>` | A view that shows an existing `Form` unchanged |
| `CScrollView` | `WFCScrollView` | A view with `SetScrollSizes` and `OnDraw` |
| `CDialog` | `WFCDialog` | A `Form` with `OnInitDialog`, `OnOK`, and `DoModal` |

`WFCFormView` and `WFCDialog` transfer data as in MFC. Override `DoDataExchange` once,
and `UpdateData` uses it in both directions:

```csharp
protected override void DoDataExchange(WFCDataExchange dx)
{
    if (Document is not ContactDocument contact)
        return;
    dx.Text(nameTextBox, ref contact.Name);
    dx.Text(ageTextBox, ref contact.Age);
    dx.MinMax(contact.Age, 0, 150);
}
```

`UpdateData(false)` shows the data, and a form view calls it when the document
changes. `UpdateData()` reads and validates it, and a dialog calls it when the user
chooses OK. Check `IsUpdatingData` in events such as `TextChanged`, so that showing a
document does not count as an edit.

A form that already exists can be a view without any changes:

```csharp
AddDocTemplate(new WFCMultiDocTemplate<CustomerDocument, WFCFormView<CustomerForm>> { /* ... */ });
```

It can implement `IWFCDocumentForm` to get the document, and `IWFCCommandTarget` to
handle commands. If it closes itself, the frame closes the document.

### 4. Add commands

A command is an enum value. Declare the commands of the application, and handle
each one in the view, document, frame, or application class that it belongs to.
`CommandMap` corresponds to the message map of MFC:

```csharp
public enum TextCommand
{
    WordWrap = 1
}

// In the constructor of TextView: ON_COMMAND and ON_UPDATE_COMMAND_UI.
CommandMap.OnCommand(TextCommand.WordWrap, () => textBox.WordWrap = !textBox.WordWrap);
CommandMap.OnUpdateCommandUI(TextCommand.WordWrap, cmdUI => cmdUI.SetCheck(textBox.WordWrap));

// In the constructor of a class derived from WFCFrame.
AddMenuCommand(viewMenu, TextCommand.WordWrap, "Word Wrap", Keys.Control | Keys.W);
toolBar.ToolBarCtrl.AddButtons(new WFCToolBarButton { Command = TextCommand.WordWrap, Text = "Word Wrap" });
```

There are no `Click` handlers to connect, and no `Enabled` or `Checked` state to
keep in sync:

- A command goes to the active view, its document, the frame, and then the
  application. The first handler ends the route.
- Update handlers set the state of every menu item and button of a command.
  Menus are updated when they open, and other items when the application is idle.
- An item is disabled while nothing on the route handles its command. Its
  shortcut then does nothing.
- `WFCCommand` contains the standard commands, such as `EditCopy`. The frame
  implements them, unless something on the route handles them.

Use `BindCommand` for menu items and status bar labels that you create yourself,
`OnCommandRange` for a range of commands, and `ExecuteCommand` to execute a
command from code. `AddAccelerator` connects a key to a command without a menu item, or
adds another key to it:

```csharp
AddAccelerator(Keys.Control | Keys.D1, TextCommand.WordWrap);
AddAccelerator(Keys.Control | Keys.Insert, WFCCommand.EditCopy);
```

Override `OnCmdMsg` to change the route. The values of all
enums must be unique in the application, and lower than 0xE000.

### Status bar

A `WFCStatusBar` shows the description of the menu item or toolbar button under the
mouse. Place one on the frame in the designer, or add it in the constructor of the frame:

```csharp
WFCStatusBar statusBar = new();
// Null is the pane for messages. The others are for Caps Lock and Num Lock.
statusBar.SetIndicators(null, WFCCommand.IndicatorCaps, WFCCommand.IndicatorNum);
Controls.Add(statusBar);
SetMessageString(TextCommand.WordWrap, "Wrap long lines at the edge of the window\nWord Wrap");
```

The text after the line feed is the tooltip of toolbar buttons that have none of their
own. In the designer, set the **Prompt** of a menu item instead. The commands of
`WFCCommand` have descriptions already. A pane can have any command: its update handler
sets the text with `SetText`, and the text is hidden while the command is disabled.
`WFCCommand.ViewStatusBar` shows and hides the bar.

### A menu for each document type

Set `MenuFactory` of a template to show another menu while a document of that type is
active. The frame shows its own menu while no document is open:

```csharp
MenuFactory = frame => ((MainFrame)frame).TextMenu
```

The function can return a second `MenuStrip` from the designer of the frame, whose
`Visible` is `False`, or create one in code with `AddMenuCommand`. `MainMenuStrip` always
is the menu of the frame. Set `MdiWindowListItem` of each menu that lists the MDI windows.

### 5. Add toolbars

Every frame has a **Standard** toolbar with the file commands, and a rebar at
each side where toolbars dock. The classes correspond to those of MFC:

| MFC | WFC |
| --- | --- |
| `CToolBarCtrl` | `WFCToolBarCtrl`: a `ToolStrip` with buttons addressed by command identifier |
| `CToolBar` | `WFCToolBar`: a command bar that docks and updates its buttons |
| `CReBar`, `CReBarCtrl` | `WFCReBar`: rows of bands with toolbars or other controls |
| `REBARBANDINFO` | `WFCReBarBand` |
| `TBBUTTON`, `TBSTYLE_*`, `TBSTATE_*` | `WFCToolBarButton`, `WFCToolBarButtonStyle`, `WFCToolBarButtonState` |
| `ID_FILE_NEW`, `ID_EDIT_UNDO`, ... | `WFCCommand`, or `WFCCommandId` for integers, implemented by `WFCFrame` |
| `ON_COMMAND` | `CommandMap.OnCommand`, or the `WFCToolBar.Command` event for a single toolbar |
| `ON_UPDATE_COMMAND_UI`, `CCmdUI` | `CommandMap.OnUpdateCommandUI`, `WFCCmdUI`, or the `WFCToolBar.UpdateCommandUI` event |
| `CFrameWnd::DockControlBar`, `FloatControlBar`, `ShowControlBar` | the same methods of `WFCFrame` |
| `CControlBar::EnableDocking` | `WFCReBarBand.AllowedSides`, `AllowFloating` |
| `CFrameWnd::SaveBarState`, `LoadBarState` | the same methods of `WFCFrame`, called automatically |
| `TOOLBAR` resource | a `WFCToolBarCtrl` in the designer |
| `CMFCToolBarsCustomizeDialog` | `WFCFrame.ShowCustomizeDialog`, `AddCustomizeCommands` |

You can design toolbars, as described [above](#design-the-main-window). To create
them in code instead, as in MFC, derive a frame and use its constructor:

```csharp
using DrSounds.WFC;

public class TextFrame : WFCFrame
{
    public TextFrame(bool useMdi) : base(useMdi)
    {
        // The frame implements the commands of WFCCommand.
        WFCToolBar editBar = new() { Name = "Edit", Title = "Edit" };
        editBar.ToolBarCtrl.AddButtons(
            new WFCToolBarButton { Command = WFCCommand.EditUndo, Text = "Undo" },
            new WFCToolBarButton { Command = WFCCommand.EditRedo, Text = "Redo" });
        DockControlBarAfter(editBar, StandardToolBar);

        // Also makes Help > About work, which has the same command.
        CommandMap.OnCommand(WFCCommand.AppAbout, () => MessageBox.Show(this, "A text editor"));
        WFCToolBar helpBar = new() { Name = "Help", Title = "Help" };
        helpBar.ToolBarCtrl.AddButtons(new WFCToolBarButton { Command = WFCCommand.AppAbout, Text = "About" });
        DockControlBar(helpBar, DockStyle.Bottom);
    }
}
```

Then return it from the application class:

```csharp
protected override WFCFrame CreateFrame() => new TextFrame(UseMdi) { App = this };
```

`DockControlBar` starts a new row and `DockControlBarAfter` continues the row of
another toolbar. `DockControlBar` also accepts other controls, such as a text
box. For image buttons, call `LoadToolBar` with a bitmap strip, the size of one
image, and the command identifiers, where `WFCToolBar.Separator` inserts a
separator. For the look of an older MFC toolbar, set `ShowGripper` of the band that
`DockControlBar` returns and `Flat` of its `ToolBarCtrl` to `false`; separators are then gaps.

### Docking and customization

![The Customize dialog, a toolbar docked at the left, and a command added to the View toolbar](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/toolbars.png)

Users can do the following without any code in the application:

- Drag the gripper or an empty part of a toolbar to resize it, to move it to another row or side
  of the window, or to float it. Hold Ctrl to prevent docking, and press Esc to
  cancel. Double-click the title of a floating toolbar to dock it again.
- Right-click a toolbar, or open **View > Toolbars**, to show, hide, and lock
  toolbars.
- Choose **Customize** there to add commands by dragging them to a toolbar,
  remove buttons by dragging them off, and create, rename, delete, and reset
  toolbars. Alt+drag moves buttons without opening the dialog.

The layout is saved when the frame closes and restored when it opens. It is a
JSON file in `WFCApp.ProfileDirectory`, by default
`%LocalAppData%\<company>\<product>`. Set `WFCApp.SaveToolBars` to `false` to turn
this off, or `WFCFrame.AllowToolBarCustomization` to `false` to keep users from
editing toolbars.

To support this, note the following:

- Add the buttons of a toolbar before docking it, and give it a stable `Name`,
  which identifies it in the saved file.
- Command identifiers must be unique within a frame, because the user can place
  a command on any toolbar. Its events are still raised by the toolbar that
  defines it.
- Buttons are identified by command identifier in the saved file, so do not
  reuse the identifier of a removed command.

Outside a `WFCFrame`, add a `WFCReBar` to any form and call `AddBar`. Its bands
can be moved within the rebar, but do not float and are not saved. `DockTo`
docks a toolbar in a standard `ToolStripContainer` instead.

### 6. Add dockable panes

A dockable pane is a window with a caption at a side of the frame, such as an
output window or a list of files. Derive from `WFCDockablePane`, which is a
`UserControl`, and design its controls, or add controls to an instance:

```csharp
public class OutputPane : WFCDockablePane
{
    public OutputPane()
    {
        Name = "Output";   // Identifies the pane in the saved layout.
        Text = "Output";   // The caption and the tab.
        Height = 140;      // The thickness of the bottom side.
        Controls.Add(new ListBox { Dock = DockStyle.Fill });
    }
}
```

Dock it in the constructor of the frame, as `CMainFrame::OnCreate` does in MFC:

```csharp
DockPane(output, DockStyle.Bottom);
DockPane(fileView, DockStyle.Left);
DockPaneAfter(classView, fileView);   // Below the file view.
AttachPane(properties, classView);    // In a tab next to the class view.
```

You can also place panes on the frame in the designer. They dock at the side of
their `Dock` property when the frame loads. The left and right sides span the
height of the frame, and toolbars stay outside the panes.

| MFC | WFC |
| --- | --- |
| `CDockablePane` | `WFCDockablePane` |
| `CFrameWndEx::DockPane`, `ShowPane` | `WFCFrame.DockPane`, `ShowPane`, or `ShowPane` of the pane |
| `CDockablePane::DockToWindow` | `WFCFrame.DockPaneAfter` |
| `CDockablePane::AttachToTabWnd`, `CTabbedPane` | `WFCFrame.AttachPane`, `TabbedPanes` |
| `CBasePane::FloatPane` | `WFCFrame.FloatPane` |
| `SetAutoHideMode`, `IsAutoHideMode` | `SetAutoHideMode`, `IsAutoHidden` |
| `EnableDocking(CBRS_ALIGN_ANY)` | `AllowedSides`, `CanFloat`, `CanClose`, `CanAutoHide` |
| `OnPressCloseButton` | the same virtual method |
| `ID_VIEW_OUTPUTWND` and `OnViewOutputWindow` | a command whose handler calls `ShowPane(!IsPaneVisible, true)` |

Users can do the following without any code in the application:

- Drag the caption to float a pane, to dock it at another side, or onto the
  caption or tabs of another pane to combine them in tabs. Drag a tab to take
  one pane out of its tabs. A blue area shows where the pane goes. Hold Ctrl to
  prevent docking, and press Esc to cancel.
- Double-click the caption to float a docked pane, or to dock a floating one
  where it was.
- Drag the edge of a side, or the divider between two panes, to resize them.
- Click the pin to let a pane hide at the side of the frame. Point at its tab
  there to open it over the documents.
- Close a pane with its close button, and show it again from **View > Toolbars**
  or by right-clicking a toolbar. Right-click a caption for more commands.

The layout of the panes is saved with the toolbars. While the focus is in a
pane, the pane comes first on the command route: handle commands with its
`CommandMap`, and Cut, Copy, Paste, and Undo act on its focused text box.

### Add a toolbox

![The example with the toolbox in two columns, as a list, and as a horizontal toolbar](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/toolbox.png)

A toolbox shows the tools of the active document type, like those of Microsoft Paint.
Give the template some tools, and the frame gets a toolbox at the left side, which
changes when the user activates another document:

```csharp
public static class Tools
{
    public static readonly WFCTool Pencil = new("Pencil", "Pencil", pencilImage)
    {
        Description = "Draw a freehand line",   // For the status bar.
        Cursor = Cursors.Cross
    };
    public static readonly WFCTool Line = new("Line", "Line", lineImage);
}

AddDocTemplate(new WFCMultiDocTemplate<DrawingDocument, DrawingView>
{
    // ...
    Tools = { Tools.Pencil, WFCTool.Separator, Tools.Line }
});
```

Every set of tools starts with `WFCTool.Pointer`, which is active until the user
chooses another. The view uses `ActiveTool`:

```csharp
protected override void OnMouseDown(MouseEventArgs e)
{
    base.OnMouseDown(e);
    if (ActiveTool == Tools.Pencil)
        StartLine(e.Location);
    // A tool that is used once ends with: ActiveTool = WFCTool.Pointer;
}
```

- The view shows the `Cursor` of the tool. Override `OnActiveToolChanged` to do more.
- Set `Tools` of a view if it needs other tools than its document type, also while it
  is open.
- The documents of a type share the active tool, and each type remembers its own.
- `Command` of a tool chooses it from a menu or with a key, for example with
  `AddMenuCommand(menu, Tools.Pencil.Command, "&Pencil")`.
- The first argument of a tool identifies it in the saved layout, so keep it stable.

The user right-clicks the toolbox to choose a layout: **Two Columns**, a **List** with
names in a dockable pane, like the Toolbox of Visual Studio, or a **Horizontal
Toolbar** or **Vertical Toolbar** with a single row. It docks, floats, and hides like other
toolbars and panes, and **Customize** edits its tools, separately for each document type.
The frame saves all of this.

To choose the first layout, or to show a toolbox that only has the pointer, call
`EnableToolBox` in the constructor of the frame:

```csharp
EnableToolBox().SetLayout(WFCToolBoxLayout.SingleRow, DockStyle.Top);
```

### 7. Choose a theme

![The example with the Office 2003, Office 2007, Office 2010, and Visual Studio 2005 themes](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/themes.png)

A visual manager draws the menus, toolbars, status bar, and dockable panes, like
`CMFCVisualManager` in MFC. Set it in `InitInstance`, or at any time later:

```csharp
WFCVisualManager.SetDefaultManager<WFCVisualManagerOffice2003>();
WFCVisualManager.SetDefaultManager(new WFCVisualManagerOffice2007(WFCOffice2007Style.Silver));
WFCVisualManager.SetDefaultManager(null);   // The default look of Windows Forms.
```

| Class | Look | Styles |
| --- | --- | --- |
| `WFCVisualManager` | The default look of Windows Forms | |
| `WFCVisualManagerWindows` | The native look and the system colors | |
| `WFCVisualManagerWindows7` | Windows 7 | |
| `WFCVisualManagerOffice2003` | Office 2003 | `Blue`, `Olive`, `Silver` |
| `WFCVisualManagerVS2005` | Visual Studio 2005 | |
| `WFCVisualManagerVS2008` | Visual Studio 2008 | |
| `WFCVisualManagerVS2010` | Visual Studio 2010 | |
| `WFCVisualManagerVS2012` | Visual Studio 2012 | |
| `WFCVisualManagerOffice2007` | Office 2007 | `LunaBlue`, `ObsidianBlack`, `Silver`, `Aqua` |
| `WFCVisualManagerOffice2010` | Office 2010 | `Silver`, `Blue`, `Black` |

Try them in the **View > Theme** menu of the example. WFC does not save the choice of the user.

Ordinary `MenuStrip`, `ToolStrip`, and `ContextMenuStrip` controls get the theme too, unless you
have set their `RenderMode` or `Renderer`. Document tabs, the title bars of other windows, and the
controls in views and dialogs keep the look of Windows. While Windows has a high-contrast theme, the default look
is used.

For a theme of your own, override the colors that you want to change:

```csharp
public class DarkRedColors : WFCColorTable
{
    public override Color MenuStripGradientBegin => Color.DarkRed;
    public override Color MenuStripGradientEnd => Color.DarkRed;
    public override Color MenuStripText => Color.White;
}

public class DarkRedManager : WFCVisualManager
{
    protected override WFCColorTable CreateColorTable() => new DarkRedColors();
}
```

Override `CreateRenderer` to draw menus and toolbars yourself, or methods such as
`OnDrawPaneCaption` and `OnFillBarBackground` for the other parts. Override
`OnChangeVisualManager` of the frame to adapt your own controls when the theme changes.

For a style that also customizes window frames, derive from `WFCVisualStyle`. It has the same
renderer, color table, and drawing overrides as a visual manager, plus window lifecycle hooks:

```csharp
public class MyStyle : WFCVisualStyle
{
    private readonly Dictionary<Form, FormBorderStyle> borders = new();

    protected override WFCColorTable CreateColorTable() => new DarkRedColors();

    protected override void OnApplyWindowStyle(Form window)
    {
        borders.Add(window, window.FormBorderStyle);
        window.FormBorderStyle = FormBorderStyle.FixedSingle;
        // A style can instead attach its own frame renderer here.
    }

    protected override void OnRemoveWindowStyle(Form window)
    {
        if (!window.IsDisposed)
            window.FormBorderStyle = borders[window];
        borders.Remove(window);
    }
}

WFCVisualManager.SetDefaultManager(new MyStyle());
```

WFC applies the hooks to its main frames, dialogs (including modal dialogs), floating bars and panes,
and MDI child windows. Call `WFCVisualStyle.ApplyToWindow(form)` for another form after configuring it
on its UI thread. Remove event handlers
and restore properties in `OnRemoveWindowStyle`: WFC calls it before reapplying a style on a manager or
skin change, when replacing the style, and when the window is disposed. The window may already be
disposed during cleanup. Override `CreateSkinColorTable`
to customize how the user's tint and accent modify the style. A custom frame renderer is responsible
for its own platform-specific drawing and window behavior.

#### Tint and accent

![The example with a skin, and the Colors dialog](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/skins.png)

A skin recolors any theme with two colors. The tint is for the menu bar, toolbars, status bar, and
panes, and the accent for the selected menu item, toolbar buttons, and the caption of the active pane:

```csharp
AddMenuCommand(viewMenu, WFCCommand.ViewSkin, "&Colors...");   // Lets the user choose the colors.
WFCVisualManager.SetSkin(new WFCSkin(tint: Color.DarkSlateBlue, accent: Color.Orange));   // Or choose them in code.
WFCVisualManager.SetSkin(new WFCSkin(accent: Color.Orange));   // The rest keeps the colors of the theme.
WFCVisualManager.SetSkin(null);
```

The Colors dialog previews the colors in the application, and saves them in the `ProfileDirectory`. They
are used again when the application starts, instead of those from code. Text turns black or white where it
would not be readable, and toolbars stay light enough for their images.

#### Title bar and borders

![The example with a title bar and borders in the colors of four themes](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/themed-frame.png)

As in Office and Visual Studio, the colors of the theme can extend to the title bar and the borders of
the frame, with rounded corners and an outer line. This is off by default. Set it in the constructor of
the frame, in the designer, or at any time later:

```csharp
UseThemedFrame = true;
```

The frame follows the theme and the skin. The size of the client area does not change, and the corners are
square while the window is maximized. Themes without colors of their own (`WFCVisualManager` and
`WFCVisualManagerWindows` without a skin) keep the title bar of Windows, and so does high contrast.
Windows draws no shadow around a themed frame. MDI child windows, floating toolbars and panes, and dialogs
keep their native title bars unless a custom `WFCVisualStyle` changes them.

In a theme of your own, override `FrameGradientBegin`, `FrameGradientEnd`, `FrameText`, `FrameBorder`, or
`FrameCornerRadius` of `WFCColorTable`; the default colors are those of the menu bar. In the example,
choose **View > Theme > Title Bar and Borders**.

#### Menu animation

Menus, submenus, and context menus fade in and out with every theme, unless the user has turned
off the animation of menus in Windows. You can change that for the application:

```csharp
WFCPopupMenu.SetAnimationType(WFCMenuAnimationType.None);   // Or Fade, whatever the user has set.
WFCPopupMenu.SetAnimationDuration(100);                     // In milliseconds. The default is 175.
```

This works for all menus in a `WFCFrame` or `WFCDialog`. Call `WFCPopupMenu.EnableAnimation` for
a menu in another form, or a `ContextMenuStrip` that you show from code.

### 8. Animate a view

The animation classes work like those of MFC. A `WFCAnimation` is a number, point,
size, rectangle, or color that changes over time. Add transitions to it, start its
group with the controller, and draw its current `Value`:

```csharp
public class MovingView : WFCView
{
    private readonly WFCAnimationController controller = new();
    private readonly WFCAnimationRect box = new(new Rectangle(10, 10, 50, 50)) { FixedSize = true };
    private readonly WFCAnimationColor color = new(Color.White);

    public MovingView()
    {
        DoubleBuffered = true;
        controller.SetRelatedWnd(this);                  // Redraw this view
        controller.EnableAnimationTimerEventHandler();   // while an animation runs.
        controller.AddAnimationObject(box);
        controller.AddAnimationObject(color);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        WFCSmoothStopTransition move = new(0.5, e.X);
        box.AddTransition(move, new WFCSmoothStopTransition(0.5, e.Y), null, null);

        // Turn red when the box has arrived.
        WFCLinearTransition green = new(0.3, 0), blue = new(0.3, 0);
        WFCKeyFrame arrived = new(move);
        green.SetKeyframes(arrived);
        blue.SetKeyframes(arrived);
        color.AddTransition(null, green, blue);

        controller.AnimateGroup(0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using SolidBrush brush = new(color.Value);
        e.Graphics.FillRectangle(brush, box.Value);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            controller.Dispose();
        base.Dispose(disposing);
    }
}
```

Transitions of one variable run one after another. A `WFCKeyFrame` is a moment,
such as the end of a transition or half a second after another keyframe, and
`SetKeyframes` starts and ends transitions there. If you start an animation while
another one runs, it continues from the current value, so the user can click again
before the box arrives.

The transitions have the names and curves of MFC. The
[porting guide](docs/mfc-porting-guide.md#animations) has a table, and
**File > New > Animation** in the example shows the walkthrough of MFC.

### 9. Make the application extensible

Documents, views, and toolbars are enough for many applications. If others should be able to extend
yours, use the optional level above them. An application that does not use it is not affected.

| Class | Purpose | Manager |
| --- | --- | --- |
| `WFCPlugin` | A group of the others that the user can enable and disable, usually from a .dll file | `App.Plugins` |
| `WFCConcept` | A whole area, such as contacts, with its document types, services, and features | `App.Concepts` |
| `WFCFeature` | Something in the frame: menu commands, a toolbar, or a dockable pane | `App.Features` |
| `WFCService` | Work without a user interface, which starts and stops with the application | `App.Services` |
| `WFCAspect` | The base class of all of them, and of kinds of your own | `WFCAspectManager<T>` |

Every aspect has an `Id`, `Title`, `Description`, and `Icon`, a `CommandMap` like that of a view or
document, and `Preferences`. Commands reach aspects last, after the application. The managers derive
from the generic `WFCAspectManager<T>`.

Load plugins in `InitInstance`, after adding your own templates:

```csharp
Plugins.LoadPlugins();
```

This loads them from the folder `Plugins` next to the program and in the user's `ProfileDirectory`,
unless you add other folders to `Plugins.Directories`. A plugin is either a .dll file in such a folder,
or a subfolder with its dependencies, such as `Plugins/Acme/Acme.dll`.

**Security:** a plugin is not isolated. It can do everything that the application can, so only load
plugins from folders that other users cannot write to.

#### Write a plugin

Create a class library that refers to `DrSounds.WFC`, and to an assembly with the interfaces of
your application if it has one:

```csharp
public class WordCountPlugin : WFCPlugin
{
    public WordCountPlugin()
    {
        Title = "Word Count";
        Icon = SystemIcons.Information;
    }

    protected override void OnActivate(WFCAspectContext context) => context.Register(new WordCountFeature());
}

public class WordCountFeature : WFCFeature
{
    private readonly WFCCommand count;
    private readonly WFCPreference<bool> countNumbers;

    public WordCountFeature()
    {
        // The number of the command cannot collide with other plugins.
        count = RegisterCommand("Count");
        CommandMap.OnCommand(count, Count);
        countNumbers = AddPreference("CountNumbers", "Count numbers as words", true);
    }

    protected override void OnAttachFrame(WFCFrameContext context)
    {
        context.AddMenuCommand("&Tools", count, "&Count Words", Keys.Control | Keys.Shift | Keys.W);
        context.AddPane(new WordCountPane(), DockStyle.Right);
    }

    private void Count() { /* Uses App.MainFrame and countNumbers.Value. */ }
}
```

The context records everything, so disabling the plugin removes its commands, bars, panes, and
document types without a restart. The user is asked to save open documents of those types first.
[WFC.Example.Plugin](https://github.com/drsounds/wfc/tree/HEAD/WFC.Example.Plugin) is a complete plugin
with a concept and a service.

Describe what a service can do with an interface, so that callers do not depend on its class:

```csharp
foreach (ISpellingChecker checker in App.Services.GetAll<ISpellingChecker>()) { /* ... */ }
```

To let plugins contribute a kind of object that only your application knows, derive a class from
`WFCAspect` and add a manager before you load the plugins. `context.Register` then accepts it:

```csharp
public abstract class Importer : WFCAspect { public abstract void Import(string path); }

AddAspectManager(new WFCAspectManager<Importer>(this));
```

#### Preferences

![The Preferences dialog with a plugin](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/preferences.png)

If the application loads plugins or has aspects with preferences, the frame adds **Tools >
Preferences**. To put the item elsewhere, connect one to `WFCCommand.ToolsPreferences` in the
constructor of the frame. In the dialog, the user enables and disables plugins, sees why one could
not be loaded, and changes the settings from `AddPreference`, which can be `bool`, `int`, `string`,
or enum values. They are saved as readable text in `Preferences.json` in the `ProfileDirectory`, so
do not use them for passwords.

## Build and release the NuGet package

On Windows, create the package locally with:

```shell
dotnet pack WFC/WFC.csproj -c Release -o ./artifacts
```

GitHub Actions builds the solution and uploads the package as a workflow
artifact on pushes and pull requests. To publish to nuget.org, configure a
[trusted publishing policy](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)
for repository owner `drsounds`, repository `wfc`, workflow file `ci.yml`,
and environment `production`. Grant it permission to push
the `DrSounds.WFC` package. Set the GitHub Actions secret `NUGET_USER`
to the nuget.org profile username that created the policy (not an email address).
Pushes to `main` publish the version specified in `WFC/WFC.csproj`. Increase
that version for each release; nuget.org does not allow overwriting a package,
and an already published version is skipped. The old `NUGET_API_KEY` secret is
no longer needed.

After nuget.org, the workflow publishes the same package to
[GitHub Packages](https://github.com/drsounds/wfc/packages) and creates a
[GitHub release](https://github.com/drsounds/wfc/releases) with the tag
`v<version>`, generated release notes, and the library and template packages.
A version that already has a release is skipped. This uses the workflow's own
token and needs no secret. To install from GitHub Packages instead of nuget.org,
[sign in with a GitHub token](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry)
and use the source `https://nuget.pkg.github.com/drsounds/index.json`.

## Build the API documentation

The API reference uses [DocFX](https://dotnet.github.io/docfx/), the .NET
documentation generator. On Windows, from the repository root:

```shell
dotnet tool install --global docfx --version 2.82.0
docfx docfx.json
```

Open `_site/index.html` to browse the generated documentation. Run
`docfx serve _site` to serve it locally. DocFX reads the library's XML comments
and builds this guide and the API reference; generated files are not tracked.

The Documentation workflow builds the site on pull requests and publishes it
to [GitHub Pages](https://drsounds.github.io/wfc/) on pushes to `main`. Rename
the repository's default branch from `master` to `main` in GitHub settings, and
in **Settings > Pages**, set the source to **GitHub Actions**. The workflow can
also be run manually from the default branch.

## License

WFC is available under the [MIT License](https://github.com/drsounds/wfc/blob/HEAD/LICENSE.txt).

The toolbar icons come from the Microsoft Visual Studio 2012 Image Library and
are not covered by the MIT License. See the
[third-party notices](https://github.com/drsounds/wfc/blob/HEAD/THIRD-PARTY-NOTICES.md).
