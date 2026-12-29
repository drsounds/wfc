namespace WFC
{
    public class WFCSingleDocTemplate<D, V> : WFCDocTemplate<D, V> where D : WFCDocument where V : WFCView
    {
        public override bool SupportsMultipleDocuments => false;
    }
}
