namespace DrSounds.WFC.Example.Plugin
{
    /// <summary>The entry point: the application creates this class and activates it if the user has not disabled it.</summary>
    public class WordCountPlugin : WFCPlugin
    {
        public WordCountPlugin()
        {
            Title = "Word Count";
            Description = "Counts the words of the active document.";
            Icon = SystemIcons.Information;
        }

        public override string Id => "se.drsounds.wfc.wordcount";

        protected override void OnActivate(WFCAspectContext context) => context.Register(new WordCountConcept());
    }

    /// <summary>Everything about counting words. A larger plugin can have several concepts.</summary>
    public class WordCountConcept : WFCConcept
    {
        public WordCountConcept() => Title = "Counting words";

        protected override void OnActivate(WFCAspectContext context)
        {
            context.Register(new WordCountService());
            context.Register(new WordCountFeature());
        }
    }

    /// <summary>What a service that counts words can do. Another plugin can replace the service that does it.</summary>
    public interface IWordCounter
    {
        int Count(string text);
    }

    /// <summary>Counts words, with a setting in <b>Tools > Preferences</b>.</summary>
    public class WordCountService : WFCService, IWordCounter
    {
        private readonly WFCPreference<bool> countNumbers;

        public WordCountService()
        {
            Title = "Word counter";
            countNumbers = AddPreference("CountNumbers", "Count numbers as words", true, "For example, 2026 is a word.");
        }

        public int Count(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Count(word => word.Any(char.IsLetter) || (countNumbers.Value && word.Any(char.IsDigit)));
    }

    /// <summary>Adds the pane and <b>Tools > Count Words</b> to the frame.</summary>
    public class WordCountFeature : WFCFeature
    {
        private readonly WFCCommand count;

        public WordCountFeature()
        {
            Title = "Word count pane";
            count = RegisterCommand("Count");
            CommandMap.OnCommand(count, Count);
            CommandMap.OnUpdateCommandUI(count, cmdUI => cmdUI.Enable(FindText() is not null));
        }

        protected override void OnAttachFrame(WFCFrameContext context)
        {
            context.AddMenuCommand("&Tools", count, "&Count Words", Keys.Control | Keys.Shift | Keys.W);
            context.AddPane(new WordCountPane(), DockStyle.Right);
        }

        private void Count()
        {
            if (App?.MainFrame is not { } frame || FindText() is not { } text
                || App.Services.GetFirst<IWordCounter>() is not { } counter)
                return;
            WordCountPane pane = frame.Panes.OfType<WordCountPane>().First();
            pane.Show(frame.GetActiveDocument()!.Title, counter.Count(text));
            pane.ShowPane(true);
        }

        private string? FindText() =>
            App?.MainFrame?.GetActiveView()?.Controls.OfType<TextBoxBase>().FirstOrDefault()?.Text;
    }

    public class WordCountPane : WFCDockablePane
    {
        private readonly Label label = new() { Dock = DockStyle.Fill, Text = "Choose Tools > Count Words." };

        public WordCountPane()
        {
            Name = "se.drsounds.wfc.wordcount";
            Text = "Word Count";
            Controls.Add(label);
        }

        public void Show(string title, int words) => label.Text = $"{title}: {words} {(words == 1 ? "word" : "words")}";
    }
}
