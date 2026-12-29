using System;
using System.Collections.Generic;
using System.Text;

namespace WFC
{
    public class WFCDocTemplate<D, V> where D : WFCDocument where V : WFCView
    {
        public required Icon Icon { get; set; }
        public required String Title { get; set; }
        public required String Description { get; set; }
    }
}
