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
- tabs or MDI windows, and printing with preview;
- commands that are handled in one place, and that keep menus, toolbars, and
  shortcuts up to date;
- toolbars that users can dock, float, and customize.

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
- ✅ 🪟 MDI child windows, or documents in tabs (`CMDIFrameWnd`, `CMDIChildWnd`)
- ✅ 🧰 Customizable rebars and toolbars that dock, float, and remember their layout (`CReBar`, `CToolBar`)
- ✅ 🎛️ Command routing with enums, for menus, toolbars, and shortcuts (`ON_COMMAND`, `ON_UPDATE_COMMAND_UI`)
- ✅ 💾 Binary serialization for loading and saving documents (`CArchive`)
- ✅ 🖨️ Print and Print Preview
- ✅ 🤖 [Porting guide](https://github.com/drsounds/wfc/blob/HEAD/docs/mfc-porting-guide.md) for developers and coding agents

**Next**

- 🔜 👀 Several views of one document, with **Window > New Window**
- 🔜 📊 Status bar with command descriptions and indicators (`CStatusBar`)
- 🔜 🕘 Recent files in the **File** menu (`CRecentFileList`)

**Later**

- 💡 📌 Dockable panes (`CDockablePane`)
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
dotnet run --project WFC.Example/WFC.Example.csproj
```

In the application, select **File > New**, choose the example document, and
type some text. Use **File > Save** to save it and **File > Open** to load it
again. The example uses MDI child windows: create multiple documents and use
the **Window** menu to switch between or arrange them. An asterisk in a window
title indicates unsaved changes. The example also supports Undo, Redo, Cut,
Copy, Paste, Print, and Print Preview.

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
supports `bool`, `byte`, `int`, `long`, `double`, and non-null `string` values.
The format is binary, not plain text. If you change it, account for existing
files (for example, by storing a format version).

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
same rendering implementation. See `ExampleView` for an implementation.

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

Documents open in tabs by default. To use MFC-style MDI child windows instead,
set `UseMdi = true` in `InitInstance` before returning. The Window menu lists
open children and provides cascade, tile, and arrange-icons commands. Closing
a document or the frame prompts to save modified documents; cancelling keeps
the affected windows open. File, edit, and print commands act on the active
document. The same template types work in both modes.

To work with documents from code, such as files on the command line, call
`NewDocument`, `OpenDocument`, and `CloseDocument` of the frame once it is
shown. `OpenDocument` chooses the template by the file extension, and activates
a file that is already open.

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
command from code. Override `OnCmdMsg` to change the route. The values of all
enums must be unique in the application, and lower than 0xE000.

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
| `CMFCToolBarsCustomizeDialog` | `WFCFrame.ShowCustomizeDialog`, `AddCustomizeCommands` |

As in MFC, derive a frame and create its toolbars in the constructor:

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
separator.

### Docking and customization

![The Customize dialog, a toolbar docked at the left, and a command added to the View toolbar](https://raw.githubusercontent.com/drsounds/wfc/HEAD/docs/toolbars.png)

Users can do the following without any code in the application:

- Drag the gripper of a toolbar to resize it, to move it to another row or side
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
