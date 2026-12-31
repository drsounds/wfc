namespace DrSounds.WFC.Example
{
    /// <summary>The commands of the application, like the <c>ID_*</c> constants in the <c>resource.h</c> of an MFC project.</summary>
    [WFCCommands]
    public enum ExampleCommand
    {
        WordWrap = 1,
        ZoomNormal = 2,
        ZoomLarge = 3,
        ViewOutput = 4,
        ViewNotes = 5,
        ThemedFrame = 6,
        // The View > Theme commands, like ID_VIEW_APPLOOK_* in an MFC project.
        ThemeDefault = 20,
        ThemeWindows = 21,
        ThemeWindows7 = 22,
        ThemeOffice2003 = 23,
        ThemeOffice2003Olive = 24,
        ThemeOffice2003Silver = 25,
        ThemeVS2005 = 26,
        ThemeOffice2007 = 27,
        ThemeOffice2007Black = 28,
        ThemeOffice2007Silver = 29,
        ThemeOffice2007Aqua = 30,
        ThemeOffice2010 = 31,
        ThemeOffice2010Blue = 32,
        ThemeOffice2010Black = 33,
        ThemeVS2008 = 34,
        ThemeVS2010 = 35,
        ThemeVS2012 = 36
    }
}
