using System;
using System.Collections.Generic;
using System.Text;

namespace WFC
{
    public abstract class WFCDocument
    {
        public void UpdateAllViews()
        {

        }
        public Image? Thumbnail { get; set; }
        public List<WFCView> Views { get; } = new List<WFCView>();
        public required String Title { get; set; }
        public abstract void Serialize(WFCArchive archive);
    }
}
