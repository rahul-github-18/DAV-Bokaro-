using System;

namespace Dav4BokaroDotNet.Models
{
    public class DropdownOption
    {
        public int Id { get; set; }
        public string DropdownKey { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
    }
}
