using System;

namespace Dav4BokaroDotNet.Models
{
    public class SiblingDetail
    {
        public int Id { get; set; }
        public int RegistrationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string AdmissionNo { get; set; } = string.Empty;
    }
}
