using System;

namespace Dav4BokaroDotNet.Models
{
    public class StreamSubjectOption
    {
        public int Id { get; set; }
        public string StreamValue { get; set; } = string.Empty; // "1", "2", "3", "4"
        public string MandatorySubjects { get; set; } = string.Empty;
        public string SubjectChoiceLabel { get; set; } = string.Empty;
        public string OptionValue { get; set; } = string.Empty; // "1", "2", etc.
        public string OptionText { get; set; } = string.Empty;  // e.g. "COMPUTER SCIENCE & PAINTING"
        public string Sub1 { get; set; } = "English";
        public string Sub2 { get; set; } = string.Empty;
        public string Sub3 { get; set; } = string.Empty;
        public string Sub4 { get; set; } = string.Empty;
        public string Sub5 { get; set; } = string.Empty;
        public string Sub6 { get; set; } = string.Empty;
    }
}
