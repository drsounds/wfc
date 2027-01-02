# Agent guide: port an MFC application to C# with WFC

This guide is for coding agents, and the people who supervise them, that port a
C++ application written in MFC to C# and Windows Forms with WFC. It gives a
procedure, translation tables, a worked example, and the places where WFC does
less than MFC. Read the [README](../README.md) first for the basics of WFC.

## Rules

1. **Preserve behavior.** Port first, improve later. Keep command identifiers,
   menu texts, shortcuts, file formats, and calculations unless the user asks
   for a change.
2. **The C++ source is the specification.** Read the code you are porting,
   including the `.rc` file and `resource.h`. Do not guess what a handler does
   from its name.
3. **Do not invent WFC members.** The library is small. If a member is not in
   this guide or in the [source](https://github.com/drsounds/wfc/tree/HEAD/WFC),
   it probably does not exist. Use plain Windows Forms where WFC has no
   equivalent.
4. **Do not drop features silently.** Leave a `// TODO(port):` comment with the
   C++ file and function, and list it in the final report.
5. **Ask before you decide** whether old files must stay readable, whether to
   replace a third-party or ActiveX control, and whether to rewrite or wrap a
   large non-UI C++ engine.
6. **Build after each step**, and keep the C++ code unchanged as a reference.

## Procedure

### 1. Take an inventory

Run these in the C++ source folder:

```shell
# Classes and their MFC bases
grep -rnE 'class .*: *public +C[A-Z]' --include='*.h' .
# Document templates, and which document, frame, and view belong together
grep -rnE -A5 'new C(Single|Multi)DocTemplate' --include='*.cpp' .
# Commands and messages
grep -rnE '\bON_[A-Z_]+' --include='*.cpp' .
# File format
grep -rnE '::Serialize\(|IMPLEMENT_SERIAL|<<|>>' --include='*.cpp' .
# Settings, threads, and things that need a decision
grep -rnE 'Get(Profile|PrivateProfile)|WriteProfile|SetRegistryKey|AfxBeginThread|AfxOle|CDatabase|CDaoDatabase|CSocket|LoadLibrary' --include='*.cpp' .
```

Resource scripts are often UTF-16, which `grep` does not search. Convert a copy
with `iconv -f UTF-16 -t UTF-8 App.rc`. Old sources may use an ANSI code page
such as Windows-1252.

Write down, as a table that you tick off as you go:

- each document type with its view, template, and file extension;
- each command identifier with its handler, its `ON_UPDATE_COMMAND_UI` handler,
  its menu item, its accelerator, and its toolbar button;
- each dialog, custom control, and third-party library;
- the fields of each `Serialize` in order, with their C++ types;
- whether the project is built with Unicode or MBCS, and 32-bit or 64-bit.

### 2. Create the project

WFC needs Windows and .NET 10. The NuGet package is `DrSounds.WFC` and the
namespace is `DrSounds.WFC`.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="DrSounds.WFC" Version="0.3.3" />
  </ItemGroup>
</Project>
```

Check for a newer version, or use a project reference to `WFC/WFC.csproj`.
Command routing with `CommandMap`, `DocumentMode`, `WFCFormView`, `WFCScrollView`,
`WFCDialog`, and designer support need version 0.2.9 or later. Version 0.2.10 adds
the command line, file types, `WFCStatusBar`, `MenuFactory`, `AddAccelerator`,
`NewWindow`, and Print Setup. Version 0.2.11 adds `ArchiveFormat`, `SerializeObject`,
`PrefixTitle`, `Flat`, and `WFCCommand.ViewToolBar`. Version 0.2.12 adds a
preview for macOS and Linux, for applications that target `net10.0`; see the
README. Version 0.2.13 adds dockable panes with `WFCDockablePane`. A `net10.0-windows` application only runs on Windows. To compile it on
Linux or macOS, pass `-p:EnableWindowsTargeting=true`.

### 3. Port in this order

Each step builds, and can be checked before the next one:

1. Data classes and calculations, without any UI. Add unit tests.
2. Documents and serialization. Test with real files from the old application.
3. The application class, templates, and an empty view, so the program starts.
4. Drawing and input of the views.
5. Commands: menus, shortcuts, toolbars, and their enabled and checked states.
6. Dialogs.
7. Printing, clipboard, settings, and the rest.
8. The [verification](#verification) list.

## Translation tables

### Application, documents, and views

| MFC | WFC or Windows Forms |
| --- | --- |
| `CWinApp`, `theApp` | A class derived from `WFCApp`; `Main` calls `new MyApp().Run()` |
| `CWinApp::InitInstance` | `WFCApp.InitInstance`. Do not create or show the frame there |
| `CWinApp::ExitInstance` | Code after `Run()` in `Main` |
| `CWinApp::OnIdle` | `Application.Idle` |
| `CMultiDocTemplate`, `CSingleDocTemplate` | `WFCMultiDocTemplate<D, V>`, `WFCSingleDocTemplate<D, V>` |
| `IDR_...` document string | `Title`, `Description`, `FileExtension`, and `Icon` of the template |
| `CMDIFrameWnd`, `CFrameWnd` | A class derived from `WFCFrame`, returned from `WFCApp.CreateFrame` |
| SDI application, with `CSingleDocTemplate` and `CFrameWnd` | `DocumentMode = WFCDocumentMode.Sdi` |
| `FWS_PREFIXTITLE`, `FWS_ADDTOTITLE` | `PrefixTitle` and `AddToTitle` of the frame. Both are `true` by default, so set `PrefixTitle` to `false` if the MFC application shows its own name first |
| `CWinApp::m_pMainWnd` | `WFCApp.MainFrame`, which is null in `InitInstance` |
| `IDR_...` menu of a document template | `MenuFactory` of the template; the menu of the frame is `IDR_MAINFRAME`. See [Menus of document templates](#menus-of-document-templates) |
| `CDocTemplate::SetDefaultTitle` | The same method. New documents are numbered, except in SDI mode |
| `CMDIFrameWnd::OnWindowNew` | `WFCCommand.WindowNew`, `WFCFrame.NewWindow`. Each window has a view of its own in `Document.Views` |
| `CMDIChildWnd` | Created by `WFCFrame` when `UseMdi` is `true`; it cannot be subclassed |
| `CDocument` | `WFCDocument` |
| `CDocument::OnNewDocument` | The constructor, or the template's `DocumentFactory` |
| `CDocument::DeleteContents` | Reset all fields when `Serialize` loads |
| `SetModifiedFlag`, `IsModified` | `SetModified`, `IsModified` |
| `GetPathName`, `GetTitle` | `FilePath` (read-only for applications), `Title`. As in MFC, the title of a file has its extension unless Windows Explorer hides it; override `GetFileTitle` of the template to change that |
| `UpdateAllViews(sender, lHint, pHint)` | `UpdateAllViews(sender, hint)`; use a record or enum as the hint |
| `CView` | `WFCView`, which is a `UserControl` |
| `CView::OnInitialUpdate` | `OnInitialUpdate`; `Document` is already set. In `WFCView` itself it does not call `OnUpdate`, unlike in `WFCScrollView`, `WFCFormView`, and MFC |
| `CView::OnUpdate` | `OnUpdate(document, hint)` |
| `CView::OnDraw(CDC*)` | `WFCScrollView.OnDraw(Graphics)`, or a `Draw(Graphics)` method called from `OnPaint`. Call it from `PrintPage` too |
| `CWnd::GetParentFrame` | `WFCView.GetParentFrame` |
| `OnPreparePrinting`, `OnPrint` | `CanPrint`, `CreatePrintDocument` |
| `CWinApp::OnFilePrintSetup`, `m_hDevMode` | `WFCCommand.FilePrintSetup`, `WFCApp.PageSettings` |
| `CWinApp::OpenDocumentFile` | `WFCFrame.OpenDocument(path)`, which also activates a file that is already open |
| `CDocTemplate::OpenDocumentFile(NULL)`, `OnFileNew` | `WFCFrame.NewDocument(template)` |
| `CDocument::OnCloseDocument`, `SaveModified` | `WFCFrame.CloseDocument(document)` |
| `CFrameWnd::GetActiveView`, `GetActiveDocument` | The same methods of `WFCFrame` |
| `CCommandLineInfo`, `ParseCommandLine`, `ProcessShellCommand` | `WFCCommandLineInfo` and the same methods of `WFCApp`; see [Files at startup](#files-at-startup) |
| `EnableShellOpen`, `RegisterShellFileTypes(TRUE)` | The same methods of `WFCApp`, for the current user and without DDE. `FileTypeId` of the template is `regFileTypeId`. `RegisterShellFileType` of a template registers only that type |
| `m_pMainWnd->DragAcceptFiles()` | `DragAcceptFiles()` in the constructor of the frame |
| `CRecentFileList` | Not in WFC. Call `OpenDocument` for the chosen file |
| `GetDocument()` | `(MyDocument)Document` |
| Extension DLLs (`AFX_EXTENSION_MODULE`) that add templates or commands | `WFCPlugin`, loaded with `Plugins.LoadPlugins()`; newer than 0.2.13. Do not add plugins to an application that has none |
| `CScrollView` | `WFCScrollView`, with `SetScrollSizes` in pixels, `GetScrollPosition`, `ScrollToPosition`, and `OnDraw` in content coordinates. Use `ClientToContent` for mouse positions |
| `CFormView` | `WFCFormView`, designed in the Windows Forms designer. `WFCFormView<TForm>` shows a `Form` |
| `CEditView`, `CRichEditView`, `CListView`, `CTreeView` | A `WFCView` with a docked `TextBox`, `RichTextBox`, `ListView`, or `TreeView` |
| `CHtmlView` | A `WFCView` with a WebView2 control |
| `CSplitterWnd` | A `WFCView` with a `SplitContainer`. Set `Document` of the inner views in `OnLoad` and override `OnCmdMsg` to offer commands to the focused one |

### Commands

| MFC | WFC or Windows Forms |
| --- | --- |
| `ID_FILE_NEW`, `ID_EDIT_UNDO`, ... | The enum `WFCCommand`, with the same values |
| `ID_...` in `resource.h` | One enum for the application, with the same values. Zero is reserved for separators |
| `BEGIN_MESSAGE_MAP` | `CommandMap`, filled in the constructor of the same view, document, frame, or application |
| `ON_COMMAND(id, OnX)` | `CommandMap.OnCommand(id, OnX)` |
| `ON_UPDATE_COMMAND_UI(id, OnUpdateX)` | `CommandMap.OnUpdateCommandUI(id, OnUpdateX)` |
| `ON_COMMAND_RANGE`, `ON_UPDATE_COMMAND_UI_RANGE` | `CommandMap.OnCommandRange`, `OnUpdateCommandUIRange`; the handler receives the enum value |
| `ON_COMMAND_EX` | Override `OnCmdMsg` and return `false` to continue the route |
| `CCmdUI*` | `WFCCmdUI`, with `Enable`, `SetCheck`, `SetRadio`, `SetText`, and `ContinueRouting` |
| Command routing (view, document, frame, application) | The same, for menus, toolbars, and shortcuts. The document template is not on the route |
| `OnCmdMsg` | Override `OnCmdMsg` of the same class, for example to add a splitter pane to the route |
| `SendMessage(WM_COMMAND, id)` | `WFCFrame.ExecuteCommand(id)`; for `PostMessage`, call it through `BeginInvoke` |
| `m_bAutoMenuEnable = FALSE` | Not in WFC; a menu item added without `BindCommand` is not updated |
| `ID_EDIT_*` handlers in the view | `Undo`, `Redo`, `Cut`, `Copy`, `Paste`, and their `Can...` properties, or `CommandMap` |
| `MENU` resource | A `MenuStrip` in the designer of the frame, with the `CommandId` of a `WFCCommandProvider` and `UseStandardBars` off; or `AddMenuCommand` and `BindCommand` in code |
| `ACCELERATORS` resource | The shortcut of `AddMenuCommand` for the key that the menu shows, and `AddAccelerator` for all others |
| `TOOLBAR` resource | A `WFCToolBarCtrl` in the designer, or `WFCToolBar.LoadToolBar` with the bitmap strip |
| `CBRS_GRIPPER`, `TBSTYLE_FLAT` | `ShowGripper` of the band that `DockControlBar` returns, and `Flat` of the `WFCToolBarCtrl`. Both are `true` by default |
| `CStatusBar`, `SetIndicators`, `ID_INDICATOR_CAPS`, ... | `WFCStatusBar` with `SetIndicators(null, WFCCommand.IndicatorCaps, ...)`, added to `Controls` of the frame. Null is `ID_SEPARATOR` |
| `ID_...` in a `STRINGTABLE`, `GetMessageString` | `SetMessageString(id, "Description\nTooltip")` of the frame, or override `GetMessageString`. `AFX_IDS_IDLEMESSAGE` is `IdleMessage` |
| `SetMessageText` | The same method of `WFCFrame` |
| `ID_VIEW_STATUS_BAR` | `WFCCommand.ViewStatusBar` |
| `ID_VIEW_TOOLBAR` | `WFCCommand.ViewToolBar`. `WFCCommand.ViewToolBars` is a submenu with all toolbars and panes instead |
| `CDockablePane`, `DockPane`, `AttachToTabWnd`, `DockToWindow` | `WFCDockablePane`, `DockPane`, `AttachPane`, `DockPaneAfter`. The panes have a [table of their own](../README.md#6-add-dockable-panes) |
| `CMFCVisualManager::SetDefaultManager(RUNTIME_CLASS(CMFCVisualManagerOffice2003))` | `WFCVisualManager.SetDefaultManager<WFCVisualManagerOffice2003>()`, and likewise for the Visual Studio, Windows, and Office managers. [All themes](../README.md#7-choose-a-theme) |
| `CMFCVisualManagerOffice2007::SetStyle` | `SetDefaultManager(new WFCVisualManagerOffice2007(WFCOffice2007Style.Silver))` |
| `CMFCPopupMenu::SetAnimationType(CMFCPopupMenu::FADE)`, `NO_ANIMATION`, `SYSTEM_DEFAULT_ANIMATION` | `WFCPopupMenu.SetAnimationType(WFCMenuAnimationType.Fade)`, `None`, `SystemDefault`. There is no `UNFOLD` or `SLIDE`; use `Fade`. `SetAnimationDuration` replaces `SetAnimationSpeed` |
| `CFrameWndEx::OnApplicationLook`, `ID_VIEW_APPLOOK_*` | `CommandMap.OnCommandRange` with a handler that calls `SetDefaultManager`, as in `ExampleFrame`. Save the choice yourself |
| `OnChangeVisualManager` | the same virtual method of `WFCFrame` |
| Title bar and borders that `CMFCVisualManagerOffice2007` draws (`IsOwnerDrawCaption`, `OnNcPaint`) | `UseThemedFrame = true` in the frame, since 0.3.3. It is off by default. [Title bar and borders](../README.md#title-bar-and-borders) |

As in MFC, an item is disabled while nothing on the route handles its command,
an update handler that only calls `SetCheck` leaves the item enabled, and a
disabled command is not executed by its shortcut either. For toolbar buttons
this requires `WFCToolBarButton.Command` with an enum value; a button with an
integer `CommandId` keeps its state when nothing handles it. Menus are updated
when they open, and toolbars and status bars when the application is idle.

Register each command in the class that has the `ON_COMMAND` entry in C++. Do
not move the handlers of views and documents to the frame.

The toolbar classes have a [table of their own](../README.md#5-add-toolbars).

### Window messages

| MFC | Windows Forms |
| --- | --- |
| `ON_WM_PAINT`, `ON_WM_ERASEBKGND` | `OnPaint`, `OnPaintBackground`; set `DoubleBuffered` instead of using a memory DC |
| `ON_WM_SIZE` | `OnResize`; set `ResizeRedraw` if the class used `CS_HREDRAW` |
| `ON_WM_LBUTTONDOWN`, `ON_WM_MOUSEMOVE`, ... | `OnMouseDown`, `OnMouseMove`; check `e.Button` |
| `SetCapture`, `ON_WM_CAPTURECHANGED` | Automatic while a button is down; `OnMouseCaptureChanged` |
| `ON_WM_KEYDOWN`, `ON_WM_CHAR` | `OnKeyDown`, `OnKeyPress`; override `IsInputKey` to receive the arrow keys |
| `ON_WM_TIMER`, `SetTimer` | `System.Windows.Forms.Timer` |
| `ON_WM_SETCURSOR` | The `Cursor` property |
| `ON_WM_CREATE`, `ON_WM_DESTROY` | The constructor or `OnLoad`; `Dispose` |
| `ON_BN_CLICKED`, `ON_EN_CHANGE`, `ON_CBN_SELCHANGE` | `Click`, `TextChanged`, `SelectedIndexChanged` |
| `ON_NOTIFY` | The matching event of the control |
| `ON_MESSAGE`, `PostMessage` to own window | A method, called through `BeginInvoke` if it was posted |
| `ON_REGISTERED_MESSAGE`, messages from other processes | Override `WndProc` |
| `Invalidate`, `InvalidateRect`, `UpdateWindow` | `Invalidate`, `Invalidate(Rectangle)`, `Update` |

Call the base method in overrides of `On...` methods. Setting `Text` or
`SelectedIndex` in code raises the change events, so guard refreshes with a flag
as `ExampleView` does.

### Drawing

| MFC | Windows Forms |
| --- | --- |
| `CPaintDC`, `CDC*` | `e.Graphics`. Use `CreateGraphics` only for measuring |
| `CPen`, `CBrush`, `CFont`, `SelectObject` | `Pen`, `Brush`, `Font` passed to each call; create them in a `using` statement |
| `COLORREF`, `RGB(r, g, b)` | `Color.FromArgb(r, g, b)`; convert stored values with `ColorTranslator.FromWin32` |
| `MoveTo`, `LineTo`, `Polyline` | `DrawLine`, `DrawLines` (at least two points) |
| `Rectangle`, `Ellipse` | `FillRectangle` and then `DrawRectangle`, and so on |
| `TextOut`, `DrawText` | `TextRenderer.DrawText` on screen, `Graphics.DrawString` when printing |
| `SetMapMode`, `SetViewportOrg` | `PageUnit`, `PageScale`, `TranslateTransform`. The y axis of `MM_LOMETRIC` and similar modes points up |
| `BitBlt`, `StretchBlt` | `DrawImage` |
| `SetROP2(R2_NOT)` for rubber bands | Store the rectangle, call `Invalidate`, and draw it in `OnPaint` |
| `SaveDC`, `RestoreDC` | `Save`, `Restore` |

GDI excludes the right and bottom edge of a rectangle, while `DrawRectangle`
includes them. Use `rect.Width - 1` and `rect.Height - 1` for the same pixels.

### Animations

These classes need a version of WFC after 0.2.13. They replace the wrapper of the
Windows Animation API in `afxanimationcontroller.h`. The names have the prefix
`WFC` instead of `C`, except that `CAnimationBaseObject` is `WFCAnimation`, and the
curves are the same as in MFC. Nothing has to be deleted: drop
`m_bAutodestroy...` and `SetAutodestroyTransitions`.

| MFC | WFC |
| --- | --- |
| `CAnimationController` | `WFCAnimationController`. Dispose it with the view |
| `CAnimationBaseObject` | `WFCAnimation` |
| `CAnimationValue`, `CAnimationPoint`, `CAnimationSize`, `CAnimationRect`, `CAnimationColor` | `WFCAnimationValue`, `WFCAnimationPoint`, `WFCAnimationSize`, `WFCAnimationRect`, `WFCAnimationColor` |
| `m_rect = CRect(...)`, `SetDefaultValue` | `DefaultValue = ...` |
| `(CRect)m_rect`, `GetValue` | `Value`. As in MFC, it changes when the controller is updated |
| `GetLeft()`, `GetR()`, `GetX()`, `GetCX()` | `Left`, `R`, `X`, `Width`, which are of the type `WFCAnimationVariable` |
| `m_bFixedSize` | `FixedSize` |
| `new CLinearTransition(duration, value)` and the other transitions | `new WFCLinearTransition(duration, value)`, with the same arguments. Durations are in seconds |
| `UI_ANIMATION_SLOPE_INCREASING` | `WFCAnimationSlope.Increasing` |
| `CCustomTransition`, `CCustomInterpolator` | A class derived from `WFCBaseTransition` whose `CreateInterpolator` returns a `WFCInterpolator` |
| `CKeyFrame`, `CreateKeyframe`, `GetKeyframeStoryboardStart`, `SetKeyframes` | `WFCKeyFrame` and the same methods |
| `AddAnimationObject`, `AnimateGroup`, `ScheduleGroup`, `IsAnimationInProgress` | The same members |
| `SetRelatedWnd`, `EnableAnimationTimerEventHandler` | The same methods. Without the timer, call `UpdateAnimationManager` |
| `EnablePriorityComparisonHandler`, `OnHasPriorityTrim` that returns `TRUE` | Remove them. A new animation always takes over |
| `EnableStoryboardEventHandler`, `EnableValueChangedEvent`, `EnableAnimationManagerEvent` | Remove them. The `On...` methods of the controller are always called |
| `GetUIAnimationManager()->AbandonAllStoryboards()` | `AbandonAllStoryboards()` |
| `GetUIAnimationTimer()->GetTime()` | `GetTime()` |

`AnimationView` in the example is the walkthrough *Adding Animation to an MFC
Project*, translated line by line.

### Dialogs

| MFC | Windows Forms |
| --- | --- |
| `CDialog`, `DoModal() == IDOK` | `WFCDialog`, `DoModal(this) == DialogResult.OK`, in a `using` statement |
| `Create` (modeless) | `Show(this)` |
| `DoDataExchange(CDataExchange*)`, `UpdateData` | `DoDataExchange(WFCDataExchange)`, `UpdateData`, also in `WFCFormView` |
| `DDX_Text`, `DDX_Check`, `DDX_Radio`, `DDX_CBIndex`, `DDX_LBIndex` | `dx.Text`, `dx.Check`, `dx.Radio`, `dx.Index`, with a field as `ref` argument |
| `DDV_MinMaxInt`, `DDV_MaxChars`, `pDX->Fail()` | `dx.MinMax`, `dx.MaxChars`, `dx.Fail(message)` |
| `OnInitDialog`, `OnOK`, `OnCancel` | The same methods. Return `false` from `OnOK` to stay open instead of not calling the base class |
| `CFileDialog`, `CColorDialog`, `CFontDialog` | `OpenFileDialog` or `SaveFileDialog`, `ColorDialog`, `FontDialog` |
| `CPropertySheet`, `CPropertyPage` | `Form` with a `TabControl`; one `UserControl` for each page |
| `AfxMessageBox` | `MessageBox.Show` with an owner; it does not default to the application name as caption |

Give the buttons the `DialogResult` `OK` or `Cancel`. Set `AcceptButton` and `CancelButton`, and keep the tab order of the resource.
Dialog units depend on the font. For the usual 8-point MS Shell Dlg at 96 DPI,
a pixel position is `x * 6 / 4` and `y * 13 / 8`. Prefer a
`TableLayoutPanel` to fixed positions if the user accepts small differences.

### Types and utilities

| C++ and MFC | C# |
| --- | --- |
| `long`, `LONG`, `INT` | `int`. In Windows C++, `long` has 32 bits |
| `DWORD`, `UINT`, `WORD`, `BYTE` | `uint`, `uint`, `ushort`, `byte` |
| `BOOL`, `bool` | `bool`. In files, `BOOL` has 4 bytes and `bool` has 1 |
| `char` | `sbyte` or `byte` for data, `char` for text. C# `char` has 16 bits |
| `LONGLONG`, `__int64`, `float` | `long`, `long`, `float` |
| `CString` | `string`. It is immutable, so assign results; `Format` becomes interpolation |
| `CArray`, `CList`, `CObArray`, `CPtrList` | `List<T>`; replace `POSITION` loops with `foreach` |
| `CMap` | `Dictionary<TKey, TValue>` |
| `CPoint`, `CSize`, `CRect` | `Point`, `Size`, `Rectangle`. `CRect(l, t, r, b)` is `Rectangle.FromLTRB` |
| `CTime`, `COleDateTime`, `CTimeSpan` | `DateTime`, `DateTime.FromOADate`, `TimeSpan` |
| `CFile`, `CStdioFile`, `CFileException` | `FileStream`, `StreamReader` or `StreamWriter`, `IOException` |
| `GetProfileInt`, `WriteProfileString` | `Registry.CurrentUser`, under `Software\<company>\<application>\<section>` |
| `AfxBeginThread` | `Task.Run`; use `await` or `BeginInvoke` to update controls |
| `CSyncObject`, `CCriticalSection` | `lock` |
| `ASSERT`, `VERIFY`, `TRACE` | `Debug.Assert`, a normal call and check, `Debug.WriteLine` |
| `DECLARE_DYNCREATE`, `RUNTIME_CLASS` | Generic type parameters or `typeof` |

- Structs that are copied by value in C++ become shared references if you
  translate them to classes. Use a `record struct`, or copy explicitly.
- Code in destructors that releases files, handles, or GDI objects belongs in
  `Dispose`, and every owner needs `using` or its own `Dispose`.
- Format and parse numbers in files and settings with
  `CultureInfo.InvariantCulture`. `CString::Format` normally uses a period,
  while C# follows the user's culture.
- A large, tested C++ engine without UI can stay in C++ behind a C interface
  and `LibraryImport`. Port the UI first, and rewrite the engine only if the
  user wants that.

## Worked example

This is a small version of the MFC *Scribble* tutorial. The parts are complete:
together they form an application.

The C++ code:

```cpp
void CScribbleDoc::Serialize(CArchive& ar)
{
    if (ar.IsStoring())
        ar << m_nPenWidth;
    else
        ar >> m_nPenWidth;
    m_strokeList.Serialize(ar);   // CTypedPtrList<CObList, CStroke*>
}

BEGIN_MESSAGE_MAP(CScribbleView, CView)
    ON_WM_LBUTTONDOWN()
    ON_WM_MOUSEMOVE()
    ON_COMMAND(ID_PEN_THICK, OnPenThick)
    ON_UPDATE_COMMAND_UI(ID_PEN_THICK, OnUpdatePenThick)
END_MESSAGE_MAP()

void CScribbleView::OnUpdatePenThick(CCmdUI* pCmdUI)
{
    pCmdUI->SetCheck(GetDocument()->m_nPenWidth > 2);
}
```

`IDR_MAINFRAME` has a menu item, the accelerator Ctrl+T, and a toolbar button
for `ID_PEN_THICK`.

### Document

`Serialize` runs for both loading and storing. `WFCArchive` has no operators, but one
method for both directions. This example uses the format of WFC. To keep the files of
the MFC application, see [Files of the old application](#files-of-the-old-application).

```csharp
using DrSounds.WFC;

public sealed class Stroke
{
    public int PenWidth;
    public List<Point> Points { get; } = new();
}

public class ScribbleDocument : WFCDocument
{
    private const int FormatVersion = 1;

    public int PenWidth { get; set; } = 2;
    public List<Stroke> Strokes { get; } = new();

    public override void Serialize(WFCArchive archive)
    {
        int version = FormatVersion;
        archive.Serialize(ref version);
        if (version != FormatVersion)
            throw new InvalidDataException($"File version {version} is not supported.");

        int penWidth = PenWidth;
        archive.Serialize(ref penWidth);
        if (archive.IsLoading)
            PenWidth = penWidth;

        archive.SerializeList(Strokes, (WFCArchive ar, ref Stroke stroke) =>
        {
            if (ar.IsLoading)
                stroke = new Stroke();
            ar.Serialize(ref stroke.PenWidth);
            ar.SerializeList(stroke.Points, (WFCArchive pointArchive, ref Point point) => pointArchive.Serialize(ref point));
        });
    }
}
```

### Commands

The `ID_*` constants become an enum:

```csharp
public enum ScribbleCommand
{
    // Keep the values of resource.h.
    PenThick = 32771
}
```

### View

```csharp
using System.Drawing.Printing;
using DrSounds.WFC;

public class ScribbleView : WFCView
{
    private Stroke? current;

    public ScribbleView()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;

        // BEGIN_MESSAGE_MAP
        CommandMap.OnCommand(ScribbleCommand.PenThick, OnPenThick);
        CommandMap.OnUpdateCommandUI(ScribbleCommand.PenThick, OnUpdatePenThick);
    }

    private ScribbleDocument? Scribble => Document as ScribbleDocument;

    // OnUpdate
    public override void OnUpdate(WFCDocument document, object? hint) => Invalidate();

    // OnDraw, for the screen and the printer
    private void Draw(Graphics graphics)
    {
        if (Scribble is not { } document)
            return;
        foreach (Stroke stroke in document.Strokes)
        {
            using Pen pen = new(Color.Black, stroke.PenWidth);
            if (stroke.Points.Count > 1)
                graphics.DrawLines(pen, stroke.Points.ToArray());
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Draw(e.Graphics);
    }

    // OnLButtonDown
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || Scribble is not { } document)
            return;
        current = new Stroke { PenWidth = document.PenWidth };
        current.Points.Add(e.Location);
        document.Strokes.Add(current);
        document.SetModified();
    }

    // OnMouseMove
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (current is null)
            return;
        current.Points.Add(e.Location);
        Invalidate();
        Scribble?.UpdateAllViews(this);
    }

    // Also raised after the button is released, like WM_CAPTURECHANGED.
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        current = null;
    }

    public override bool CanPrint => Scribble is not null;

    public override PrintDocument CreatePrintDocument()
    {
        PrintDocument printDocument = new() { DocumentName = Document.Title };
        printDocument.PrintPage += (_, e) =>
        {
            if (e.Graphics is not { } graphics)
                return;
            graphics.TranslateTransform(e.MarginBounds.Left, e.MarginBounds.Top);
            Draw(graphics);
        };
        return printDocument;
    }

    private void OnPenThick()
    {
        if (Scribble is not { } document)
            return;
        document.PenWidth = document.PenWidth > 2 ? 2 : 5;
        document.SetModified();
    }

    private void OnUpdatePenThick(WFCCmdUI cmdUI) => cmdUI.SetCheck(Scribble?.PenWidth > 2);
}
```

### Frame

The frame creates the menu and the toolbar. It does not handle the command,
because the view does. `Text` is the name of the application, and the frame adds
the title of the document.

This example adds to the standard menu in code. If the application has a menu and
toolbars of its own, port them to a frame in the designer instead, as described in
[Design the main window](../README.md#design-the-main-window).

```csharp
using DrSounds.WFC;

public class ScribbleFrame : WFCFrame
{
    public ScribbleFrame(bool useMdi) : base(useMdi)
    {
        Text = "Scribble";

        ToolStripMenuItem penMenu = new("&Pen");
        AddMenuCommand(penMenu, ScribbleCommand.PenThick, "&Thick Line", Keys.Control | Keys.T);
        MainMenuStrip!.Items.Insert(2, penMenu);

        WFCToolBar penBar = new() { Name = "Pen", Title = "Pen" };
        penBar.ToolBarCtrl.AddButtons(new WFCToolBarButton
        {
            Command = ScribbleCommand.PenThick,
            Text = "Thick",
            Style = WFCToolBarButtonStyle.Check
        });
        DockControlBarAfter(penBar, StandardToolBar);
    }
}
```

### Application

```csharp
using DrSounds.WFC;

public class ScribbleApp : WFCApp
{
    public override bool InitInstance()
    {
        UseMdi = true;
        AddDocTemplate(new WFCMultiDocTemplate<ScribbleDocument, ScribbleView>
        {
            Icon = SystemIcons.Application,
            Title = "Scribble",
            Description = "A drawing",
            FileExtension = ".scb"
        });
        return true;
    }

    protected override WFCFrame CreateFrame() => new ScribbleFrame(UseMdi) { App = this };
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        new ScribbleApp().Run();
    }
}
```

### Files at startup

The end of `InitInstance` is almost the same as in MFC. It opens or prints the file on
the command line, or creates a document:

```csharp
using DrSounds.WFC;

public class ScribbleShellApp : ScribbleApp
{
    public override bool InitInstance()
    {
        if (!base.InitInstance())
            return false;

        EnableShellOpen();
        RegisterShellFileTypes(true);

        WFCCommandLineInfo commandLine = new();
        ParseCommandLine(commandLine);
        return ProcessShellCommand(commandLine);
    }
}
```

- The frame does not exist yet in `InitInstance`. `ProcessShellCommand` remembers the
  command until the frame is shown, so do not port `ShowWindow` and `UpdateWindow`.
- If a file cannot be opened, the application shows the error and keeps running, while
  an MFC application exits.
- Only call `RegisterShellFileTypes` if the MFC application did. Otherwise leave it to
  the installer.
- Call `DragAcceptFiles()` in the constructor of the frame, not here.

### Menus of document templates

An MDI application in MFC has the menu `IDR_MAINFRAME` while no document is open, and one
`IDR_...TYPE` menu for each template. Build the first in the frame, and return the
others from `MenuFactory`:

```csharp
using DrSounds.WFC;

public static class ScribbleMenus
{
    // MenuFactory = ScribbleMenus.CreateDocumentMenu
    public static MenuStrip CreateDocumentMenu(WFCFrame frame)
    {
        ToolStripMenuItem file = new("&File");
        frame.AddMenuCommand(file, WFCCommand.FileNew, "&New", Keys.Control | Keys.N);
        frame.AddMenuCommand(file, WFCCommand.FileSave, "&Save", Keys.Control | Keys.S);
        ToolStripMenuItem window = new("&Window");
        frame.AddMenuCommand(window, WFCCommand.WindowNew, "&New Window");
        MenuStrip menu = new() { MdiWindowListItem = window };
        menu.Items.AddRange([file, window]);
        return menu;
    }
}
```

The shortcuts of a menu only work while it is shown. Those of the frame's own menu, and
keys from `AddAccelerator`, always work.

## Files of the old application

By default, `WFCArchive` writes a format of its own, which is **not** that of
`CArchive`. Set `ArchiveFormat` of the template to read and write the files of the MFC
application. Ask the user which of these they need:

- **Same format.** Set `ArchiveFormat`. This is required if the old and new
  applications share files.
- **New format only.** Leave `ArchiveFormat` alone and use a new file extension, so that
  old files are not opened by mistake.
- **Import.** Open old files with one template and `ArchiveFormat`, and save them with
  another.

| `ArchiveFormat` | The MFC application is built with |
| --- | --- |
| `WFCArchiveFormat.MfcUnicode` | Unicode, the default of Visual Studio |
| `WFCArchiveFormat.MfcAnsi` | MBCS or neither. Set `AnsiCodePage` too if the files come from Windows in another language |

Then translate `Serialize` line by line:

| `CArchive` | `WFCArchive` |
| --- | --- |
| `ar << m_n`, `ar >> m_n` | `ar.Serialize(ref n)`, with a variable that has the size of the C++ type. `long` is `int`, `DWORD` and `COLORREF` are `uint`, and `WORD` is `ushort` |
| `BOOL` | `SerializeBool32`; the C++ type `bool` is `Serialize(ref bool)` |
| `CString`, `CPoint`, `CSize`, `CRect` | `Serialize` with `string`, `Point`, `Size`, `Rectangle` |
| `WriteCount`, `ReadCount` | `SerializeCount` |
| `m_array.Serialize(ar)` of `CArray`, `CList`, `CStringArray`, `CObList`, ... | `SerializeList` |
| `ar << pObject`, `ar >> pObject` | `SerializeObject` |
| `IMPLEMENT_SERIAL(CStroke, CObject, 1)` | `WFCArchive.RegisterClass<Stroke>("CStroke", 1)` in `InitInstance`, with the name of the C++ class |
| `VERSIONABLE_SCHEMA`, `GetObjectSchema` | The argument `versionable`, and `ObjectSchema` |
| `ar.Read`, `ar.Write` | `SerializeBytes` |
| `ar.GetFile()` | `BaseStream` |
| Embedded objects, `m_member.Serialize(ar)` | A method that serializes the fields |

`CArray<T>` writes the raw memory of its elements by default, including padding,
unless the application specializes `SerializeElements`. The same applies to
`ar.Write(&data, sizeof(data))`. Check the layout of the struct, its
`#pragma pack`, and whether the old application was 32-bit or 64-bit. Read the padding
with `SerializeBytes`.

How MFC stores `CMap`, `CTime`, and other types that are not in the table is in the
source of MFC. Test with real files: open one, save it under another name without
changes, and compare the bytes.

This is a document of an MFC application with a `CObList` of `CStroke` objects.
`CStroke::Serialize` stores its pen width as a `WORD` and its points as a
`CArray<CPoint, CPoint>`:

```csharp
using DrSounds.WFC;

public sealed class SerialStroke : IWFCSerializable
{
    public ushort PenWidth;
    public List<Point> Points { get; } = new();

    public void Serialize(WFCArchive archive)
    {
        archive.Serialize(ref PenWidth);
        archive.SerializeList(Points, (WFCArchive ar, ref Point point) => ar.Serialize(ref point));
    }
}

public class SerialScribbleDocument : WFCDocument
{
    public int PenWidth = 2;
    public List<SerialStroke?> Strokes { get; } = new();

    public override void Serialize(WFCArchive archive)
    {
        archive.Serialize(ref PenWidth);
        archive.SerializeList(Strokes, (WFCArchive ar, ref SerialStroke? stroke) => ar.SerializeObject(ref stroke));
    }

    // Call this in InitInstance.
    public static WFCDocTemplate CreateTemplate()
    {
        WFCArchive.RegisterClass<SerialStroke>("CStroke", 1);
        return new WFCMultiDocTemplate<SerialScribbleDocument, WFCView>
        {
            Icon = SystemIcons.Application,
            Title = "Scribble",
            Description = "A drawing",
            FileExtension = ".scb",
            ArchiveFormat = WFCArchiveFormat.MfcUnicode,
            DocumentFactory = () => new SerialScribbleDocument { Title = "" }
        };
    }
}
```

For text, XML, and other formats that do not use `CArchive`, read or write
`archive.BaseStream` in `Serialize`. Leave it open.

## Where WFC does less than MFC

This describes version 0.3.3. Check the source before you work around something,
because it may have been added since. If the application needs a feature that is
missing here, tell the user, and suggest adding it to WFC instead of copying
large parts of `WFCFrame`.

| Missing or different | What to do |
| --- | --- |
| A window has one view, and only MDI documents can have several windows | Use one `WFCView` with a `SplitContainer` for splitters |
| `Icon` of a template is shown in MDI windows, but not in tabs or in the frame | Set `Icon` of the frame in its constructor |
| Accelerators belong to the frame, not to a document template | Handle the command in the view or document, so that the key does nothing elsewhere |
| `/dde`, `/p`, and `/pt` are supported, but not `/Automation`, `/Embedding`, or `/unregister` | Derive from `WFCCommandLineInfo` and override `ParseParam` |
| No recent files in the **File** menu | Report it if it matters |
| **Help > About** does nothing | Handle `WFCCommand.AppAbout` in the application, as `ID_APP_ABOUT` in MFC |
| `SetRadio` shows a check mark in menus, not a bullet | Report it if it matters |
| The route has no document template and no child frame. In a view with several panes, WFC does not know which one is active | Override `OnCmdMsg` |
| Ctrl+Z, Y, X, C, V, and P go to the active view first, even if a text box in it or in a toolbar has the focus | Use `WFCFormView`, which passes them to its focused text box, or implement `Can...` and the edit methods |
| `WFCScrollView` has no mapping modes, and scrolls in pixels | Use `Graphics.PageUnit` and transforms in `OnDraw` |
| No ribbon | Use a `MenuStrip` and toolbars |
| Visual managers draw menus, toolbars, the status bar, panes, and with `UseThemedFrame` the frame, but not document tabs, MDI child windows, or controls in views. There is none for Office XP | Use the closest one, or derive from `WFCVisualManager` |
| Panes dock one after another at a side, not in nested rows and columns, and have no docking markers or tabbed documents | Dock them with `DockPaneAfter` and `AttachPane` |
| `ProfileDirectory` stores toolbars, and the `Preferences` of `WFCAspect` classes, which are newer than 0.2.13 | Use the registry or your own file for other settings |
| `CLinearTransitionFromSpeed`, `CParabolicTransitionFromAcceleration`, and `CSmoothStopTransition` start and end like MFC between two keyframes, but are not identical in the middle | Give the transition its own duration if it matters |
| A new animation cannot wait for or be refused by a running one (`OnHasPriority...` that returns `FALSE`, `SetLongestAcceptableDelay`) | Check `IsAnimationInProgress`, or start it from `OnStoryboardStatusChanged` |
| No `CAnimateCtrl` for AVI files | Use a `PictureBox` with an animated GIF |
| No OLE documents, OLE containers, ODBC, or DAO classes | Ask the user what should replace them |

## Common mistakes

- Creating a document with `new` needs `Title`, which is `required`: for example
  `DocumentFactory = () => new MyDocument { Title = "" }`. The template replaces
  the title.
- Calling `SetModified` in `Serialize` or while a view loads its controls marks
  an unchanged document as modified.
- Forgetting to call `UpdateAllViews` after changing the document in a command.
- Changing the order or type of serialized fields without a new version number.
- Giving two commands the same number, also in different enums. All enums share
  one range of numbers, and `WFCCommand` uses numbers from 0xE100.
- Reusing a command identifier. The saved toolbars refer to it.
- Accessing controls from a background thread. MFC often tolerated it through
  raw handles; Windows Forms does not.
- Relying on integer overflow or on implicit narrowing without checking the C++
  types. C# needs explicit casts, and `unchecked` in constant expressions.
- Letting the text layout of a port differ because of DPI.
  `ApplicationConfiguration.Initialize` makes the application aware of the
  system DPI by default, while many MFC applications are not aware of it. Test
  at 100% and 150%.

## Verification

Compare with the old application, not only with the source. If you cannot run
Windows applications, say so in the report, and give the user this list:

- [ ] The solution builds without errors or new warnings.
- [ ] Every row of the inventory is ported or listed as missing.
- [ ] Old files open with the same content, or are rejected with a clear message.
- [ ] Saving, closing, and reopening a document keeps all its content. In the
      same-format case, an unchanged file is byte-for-byte equal after saving.
- [ ] Closing with unsaved changes asks to save, and Cancel keeps the window.
- [ ] Every menu item, shortcut, and toolbar button works, and is enabled and
      checked in the same situations as before.
- [ ] Two open documents do not affect each other.
- [ ] Printing and preview match, including the page count.
- [ ] Dialogs validate the same input, and Esc and Enter work.
- [ ] The application works at 150% scaling and with a non-English culture.

End with a report that lists what was ported, what is missing and why, the
decisions the user made, what you tested and how, and what you did not test.
