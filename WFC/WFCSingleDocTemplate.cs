namespace DrSounds.WFC
{
    /// <summary>A template that allows one document per template in the frame.</summary>
    /// <typeparam name="D">The document type.</typeparam>
    /// <typeparam name="V">The view type.</typeparam>
    public class WFCSingleDocTemplate<D, V> : WFCDocTemplate<D, V> where D : WFCDocument where V : WFCView
    {
        /// <inheritdoc />
        public override bool SupportsMultipleDocuments => false;
    }
}
