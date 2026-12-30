using System;
using System.Collections.Generic;
using System.Text;

namespace DrSounds.WFC.Example
{
    public class ExampleDocument : WFCDocument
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
}
