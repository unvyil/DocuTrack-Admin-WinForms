using System;

namespace DocuTrack_Admin
{
    public class Document
    {
        public string document_id { get; set; }
        public string title { get; set; }
        public string doc_type { get; set; }
        public string description { get; set; }
        public string submitted_by { get; set; }
        public string email { get; set; }
        public string user_role { get; set; }
        public DateTime date_submitted { get; set; }
        public string status { get; set; }
        public string qr_code_data { get; set; }
    }
}