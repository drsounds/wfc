using System;
using System.Collections.Generic;
using System.Text;

namespace WFC
{
    public abstract class WFCApp
    {
        public abstract bool InitInstance();
        public void AddDocTemplate<D, V>(WFCDocTemplate<D, V> docTemplate) where D : WFCDocument where V : WFCView
        {
            // Implementation for adding a document template
            throw new NotImplementedException();
        }
    }
}
