using DrSounds.WFC;

namespace WfcApp1
{
    public class MainDocument : WFCDocument
    {
        public string Content = string.Empty;

        public override void Serialize(WFCArchive archive)
        {
            archive.Serialize(ref Content);
        }
    }
}
