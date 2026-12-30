namespace DrSounds.WFC.Example
{
    public class ContactDocument : WFCDocument
    {
        public string Name = string.Empty;
        public int Age;
        public bool IsCustomer;
        public string Notes = string.Empty;

        public override void Serialize(WFCArchive archive)
        {
            archive.Serialize(ref Name);
            archive.Serialize(ref Age);
            archive.Serialize(ref IsCustomer);
            archive.Serialize(ref Notes);
        }
    }
}
