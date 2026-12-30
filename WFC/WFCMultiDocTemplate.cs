using System;
using System.Collections.Generic;
using System.Text;

namespace DrSounds.WFC
{
    /// <summary>A template that allows multiple documents of the same type in the frame.</summary>
    /// <typeparam name="D">The document type.</typeparam>
    /// <typeparam name="V">The view type.</typeparam>
    public class WFCMultiDocTemplate<D, V> : WFCDocTemplate<D, V> where D : WFCDocument where V : WFCView
    {
    }
}
