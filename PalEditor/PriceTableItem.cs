using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace PalEditor
{
    public class PriceTableItem
    {
        public string __rowName { get; set; }
        public string PassiveSkill { get; set; }
        public string Price { get; set; }
        public string RequireItemId { get; set; }
    }

    public class TextDataItem
    {
        public string __rowName { get; set; }
        public string Base { get; set; }
        public string Table { get; set; }
        public string Key { get; set; }
        public string Text { get; set; }
        public string Namespace { get; set; }

        public bool IsTextPropertyFormat => !string.IsNullOrEmpty(Base) && !string.IsNullOrEmpty(Table);
    }


}
