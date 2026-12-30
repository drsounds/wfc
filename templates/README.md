# WFC templates

Templates for [WFC](https://github.com/drsounds/wfc) applications whose main window, views, and dialogs you edit in the
Windows Forms designer.

| Short name | Creates |
| --- | --- |
| `wfc-app` | An application. `--mode` is `Tabbed`, `Mdi`, or `Sdi` |
| `wfc-frame` | A main window with the standard menu and toolbars. It has the same `--mode` |
| `wfc-formview` | A view that is designed like a form |
| `wfc-dialog` | A dialog with OK and Cancel |

From a copy of the repository:

```shell
dotnet new install ./templates/content/wfc-app
dotnet new install ./templates/content/wfc-frame
dotnet new install ./templates/content/wfc-formview
dotnet new install ./templates/content/wfc-dialog

dotnet new wfc-app --name MyApp --mode Sdi
cd MyApp
dotnet new wfc-formview --name CustomerView
```

`wfc-app` is also listed in the New Project dialog of Visual Studio. Add the other files to a project with `dotnet new`
in its folder.
