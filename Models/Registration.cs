using System;

namespace Dav4BokaroDotNet.Models
{
    public class Registration
    {
        public int Id { get; set; }
        
        // REGISTRATION CLASS
        public string reg_class { get; set; } = "XI";
        
        // APPLICANT'S PARTICULARS
        public string email { get; set; } = string.Empty;
        public string contact_no { get; set; } = string.Empty;
        
        // STUDENT'S PARTICULARS
        public string first_nm { get; set; } = string.Empty;
        public string middle_nm { get; set; } = string.Empty;
        public string last_nm { get; set; } = string.Empty;
        public DateTime dob { get; set; }
        public string dob_no { get; set; } = "NA";
        public string stu_age_no { get; set; } = string.Empty;
        public string gender { get; set; } = string.Empty;
        public string blood_grp { get; set; } = string.Empty;
        public string religion { get; set; } = string.Empty;
        public string stu_caste { get; set; } = string.Empty;
        public string category { get; set; } = string.Empty;
        public string nationality { get; set; } = "INDIAN";
        public string mother_tounge { get; set; } = "HINDI";
        public string stu_aadhaar_no { get; set; } = string.Empty;
        public string stu_spcial_need { get; set; } = string.Empty;
        public string? special_need_write { get; set; }
        public string add_proff_doc { get; set; } = string.Empty;
        public string? doc_det_write { get; set; }
        
        // RESIDENTIAL ADDRESS
        public string r_house_no { get; set; } = string.Empty;
        public string r_road_street { get; set; } = string.Empty;
        public string r_locality { get; set; } = string.Empty;
        public string r_ps_po { get; set; } = string.Empty;
        public string r_district { get; set; } = string.Empty;
        public string r_pin_code { get; set; } = string.Empty;
        public string r_state { get; set; } = string.Empty;
        public string r_country { get; set; } = "INDIA";
        
        // PERMANENT ADDRESS
        public string p_house_no { get; set; } = string.Empty;
        public string p_road_street { get; set; } = string.Empty;
        public string p_locality { get; set; } = string.Empty;
        public string p_ps_po { get; set; } = string.Empty;
        public string p_district { get; set; } = string.Empty;
        public string p_pin_code { get; set; } = string.Empty;
        public string p_state { get; set; } = string.Empty;
        public string p_country { get; set; } = "INDIA";
        
        // DETAILS OF STUDENT'S PREVIOUS-SCHOOL
        public string last_attended_sch { get; set; } = string.Empty;
        public string board { get; set; } = string.Empty;
        public string med_of_ins { get; set; } = string.Empty;
        public double class_xi_percent { get; set; }
        public double class_x_percent { get; set; }
        
        // XI SUBJECT CHOICE DETAILS
        public string stream { get; set; } = string.Empty;
        public string sub1 { get; set; } = "English";
        public string sub2 { get; set; } = string.Empty;
        public string sub3 { get; set; } = string.Empty;
        public string sub4 { get; set; } = string.Empty;
        public string sub5 { get; set; } = string.Empty;
        public string sub6 { get; set; } = string.Empty;
        
        // FATHER'S DETAILS
        public string f_pre_nm { get; set; } = string.Empty;
        public string f_nm { get; set; } = string.Empty;
        public string f_aadhaar_no { get; set; } = string.Empty;
        public string f_edu_quali { get; set; } = string.Empty;
        public string f_income { get; set; } = string.Empty;
        public string f_occupation { get; set; } = string.Empty;
        public string f_alumni { get; set; } = "NO";
        public string? f_alumni_write { get; set; }
        
        // FATHER'S OCCUPATION DETAILS (DYNAMIC)
        public string? f_buss_firm { get; set; }
        public string? f_buss_type { get; set; }
        public string? f_buss_shopkeeper { get; set; }
        public string? f_buss_ownership { get; set; }
        public string? f_self_employed { get; set; }
        public string? f_service_org { get; set; }
        public string? f_service_degi { get; set; }
        public string? f_service_mob_no { get; set; }
        public string? f_service_add { get; set; }

        // MOTHER'S DETAILS
        public string m_pre_nm { get; set; } = string.Empty;
        public string m_nm { get; set; } = string.Empty;
        public string m_aadhaar_no { get; set; } = string.Empty;
        public string m_edu_quali { get; set; } = string.Empty;
        public string m_income { get; set; } = string.Empty;
        public string m_occupation { get; set; } = string.Empty;
        public string m_alumni { get; set; } = "NO";
        public string? m_alumni_write { get; set; }

        // MOTHER'S OCCUPATION DETAILS (DYNAMIC)
        public string? m_buss_firm { get; set; }
        public string? m_buss_type { get; set; }
        public string? m_buss_shopkeeper { get; set; }
        public string? m_buss_ownership { get; set; }
        public string? m_self_employed { get; set; }
        public string? m_service_org { get; set; }
        public string? m_service_degi { get; set; }
        public string? m_service_mob_no { get; set; }
        public string? m_service_add { get; set; }

        // SIBLING'S DETAILS
        public string no_boy { get; set; } = string.Empty;
        public string no_girl { get; set; } = string.Empty;
        public string tot_child { get; set; } = string.Empty;
        public string sibling_curr_studying { get; set; } = "NO";
        public string? first_sibling_name { get; set; }
        public string? first_sibling_class { get; set; }
        public string? first_sibling_adm_no { get; set; }
        public string? second_sibling_name { get; set; }
        public string? second_sibling_class { get; set; }
        public string? second_sibling_adm_no { get; set; }
        
        // OTHER DETAILS
        public string is_transport { get; set; } = "NO";
        public string? bus_distance_write { get; set; }
        
        // EMPLOYEE DETAILS (DYNAMIC CATEGORY)
        public string? emp_no { get; set; }

        // PROFICIENCY AND ACADEMIC PERFORMANCE (DYNAMIC)
        public string proficiency { get; set; } = "NO";
        public string? profincy_write { get; set; }
        public string academic_performance { get; set; } = "NO";
        public string? exemplary_textbox { get; set; }

        // PHOTOGRAPHS
        public byte[]? stu_photo { get; set; }
        public byte[]? fat_photo { get; set; }
        public byte[]? mot_photo { get; set; }
        
        // PAYMENT DETAILS
        public bool IsPaid { get; set; } = false;
        public string? PaymentTxnId { get; set; }
        public DateTime? PaymentDate { get; set; }
        public double PaymentAmount { get; set; } = 0.0;
        
        public DateTime CreatedAt { get; set; }
    }
}
