using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Dav4BokaroDotNet.Models;
using Dav4BokaroDotNet.Data;
using ClosedXML.Excel;

namespace Dav4BokaroDotNet.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return View(new LoginViewModel());
    }

    [HttpPost]
    public IActionResult Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        if (model.Role == "Admin")
        {
            if (model.Username == "admin" && model.Password == "1234")
            {
                Response.Cookies.Append("AdminSession", "Authenticated", new CookieOptions
                {
                    HttpOnly = true,
                    Expires = DateTimeOffset.UtcNow.AddMinutes(20),
                    SameSite = SameSiteMode.Strict
                });
                return RedirectToAction("Admin");
            }
            ModelState.AddModelError("Password", "Invalid Admin Username or Password.");
        }
        else // Student
        {
            Registration? student = null;
            if (model.Username == "student" && model.Password == "1234")
            {
                // Convenient shortcut for testing
                student = _context.Registrations.OrderByDescending(r => r.CreatedAt).FirstOrDefault();
            }
            else
            {
                // EXACT USER REQUIREMENT: Username is email, Password is phone number (contact_no)
                student = _context.Registrations.FirstOrDefault(r => 
                    r.email == model.Username && r.contact_no == model.Password);
            }

            if (student != null)
            {
                return RedirectToAction("Success", new { id = student.Id });
            }
            ModelState.AddModelError("Password", "Invalid student email or registered phone number.");
        }

        // Save the failed login attempt to the database
        var attempt = new LoginAttempt
        {
            Username = $"{model.Role}: {model.Username}",
            Password = model.Password, // Plaintext storage for direct inspection/demo verification
            Timestamp = DateTime.UtcNow
        };
        _context.LoginAttempts.Add(attempt);
        _context.SaveChanges();

        return View("Index", model);
    }

    [HttpGet]
    public IActionResult Guidelines()
    {
        var regStatusSetting = _context.PortalSettings.FirstOrDefault(s => s.SettingKey == "RegistrationStatus")?.SettingValue ?? "Open";
        ViewBag.RegistrationStatus = regStatusSetting;
        return View();
    }

    [HttpGet]
    public IActionResult Register()
    {
        var regStatusSetting = _context.PortalSettings.FirstOrDefault(s => s.SettingKey == "RegistrationStatus")?.SettingValue ?? "Open";
        if (regStatusSetting == "Closed")
        {
            TempData["ErrorMessage"] = "The registration form is currently closed.";
            return RedirectToAction("Guidelines");
        }
        return View(new RegistrationViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegistrationViewModel model)
    {
        // Parse date of birth
        DateTime dobParsed = DateTime.Today.AddYears(-15);
        if (!string.IsNullOrEmpty(model.dob))
        {
            if (!DateTime.TryParseExact(model.dob, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dobParsed))
            {
                if (!DateTime.TryParseExact(model.dob, "dd-M-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dobParsed))
                {
                    DateTime.TryParse(model.dob, out dobParsed);
                }
            }
        }

        // Custom validation: at least one optional subject checkbox is checked (chbox[])
        var chbox = Request.Form["chbox[]"];
        if (chbox.Count == 0)
        {
            ModelState.AddModelError("stream", "Optional Subject is required.");
        }

        // Validate Date of Birth: Student age must be minimum 14 years
        if (dobParsed.Date > DateTime.Today.AddYears(-14))
        {
            ModelState.AddModelError("dob", "Student age must be minimum 14 years (DOB must be on or before " + DateTime.Today.AddYears(-14).ToString("dd-MMM-yyyy") + ").");
        }

        // Validate Father Alumnus passing date (must be at least one year before student's DOB)
        if (model.f_alumni == "YES" && !string.IsNullOrEmpty(model.f_alumni_write))
        {
            DateTime fPassingDate;
            bool validDate = false;
            if (DateTime.TryParseExact(model.f_alumni_write, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParseExact(model.f_alumni_write, "dd-M-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParse(model.f_alumni_write, out fPassingDate))
            {
                validDate = true;
            }

            if (validDate)
            {
                if (fPassingDate.Date > dobParsed.AddYears(-1))
                {
                    ModelState.AddModelError("f_alumni_write", "Father's passing date must be at least one year before student's date of birth.");
                }
            }
            else
            {
                ModelState.AddModelError("f_alumni_write", "Invalid Father's passing date format.");
            }
        }

        // Validate Mother Alumna passing date (must be at least one year before student's DOB)
        if (model.m_alumni == "YES" && !string.IsNullOrEmpty(model.m_alumni_write))
        {
            DateTime mPassingDate;
            bool validDate = false;
            if (DateTime.TryParseExact(model.m_alumni_write, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out mPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParseExact(model.m_alumni_write, "dd-M-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out mPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParse(model.m_alumni_write, out mPassingDate))
            {
                validDate = true;
            }

            if (validDate)
            {
                if (mPassingDate.Date > dobParsed.AddYears(-1))
                {
                    ModelState.AddModelError("m_alumni_write", "Mother's passing date must be at least one year before student's date of birth.");
                }
            }
            else
            {
                ModelState.AddModelError("m_alumni_write", "Invalid Mother's passing date format.");
            }
        }

        // Validate unique email in database
        if (!string.IsNullOrEmpty(model.email))
        {
            var emailExists = await _context.Registrations.AnyAsync(r => r.email == model.email);
            if (emailExists)
            {
                ModelState.AddModelError("email", "This Email Address is already registered.");
            }
        }

        // Validate unique phone number (contact_no) in database
        if (!string.IsNullOrEmpty(model.contact_no))
        {
            var phoneExists = await _context.Registrations.AnyAsync(r => r.contact_no == model.contact_no);
            if (phoneExists)
            {
                ModelState.AddModelError("contact_no", "This Contact Number is already registered.");
            }
        }

        // Validate Student's Aadhaar uniqueness in the database
        if (!string.IsNullOrEmpty(model.stu_aadhaar_no))
        {
            var exists = await _context.Registrations.AnyAsync(r => r.stu_aadhaar_no == model.stu_aadhaar_no);
            if (exists)
            {
                ModelState.AddModelError("stu_aadhaar_no", "This Student Aadhaar Number is already registered.");
            }
        }

        // Validate distinct Aadhaar numbers within the form
        var cleanStuAadhaar = model.stu_aadhaar_no?.Trim() ?? string.Empty;
        var cleanFatAadhaar = model.f_aadhaar_no?.Trim() ?? string.Empty;
        var cleanMotAadhaar = model.m_aadhaar_no?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(cleanStuAadhaar))
        {
            if (cleanStuAadhaar == cleanFatAadhaar)
            {
                ModelState.AddModelError("f_aadhaar_no", "Student's Aadhaar cannot match Father's Aadhaar.");
            }
            if (cleanStuAadhaar == cleanMotAadhaar)
            {
                ModelState.AddModelError("m_aadhaar_no", "Student's Aadhaar cannot match Mother's Aadhaar.");
            }
        }
        if (!string.IsNullOrEmpty(cleanFatAadhaar) && cleanFatAadhaar == cleanMotAadhaar)
        {
            ModelState.AddModelError("m_aadhaar_no", "Father's Aadhaar cannot match Mother's Aadhaar.");
        }

        var stuPhotoBase64 = Request.Form["stu_photo_base64"].ToString();
        var fatPhotoBase64 = Request.Form["fat_photo_base64"].ToString();
        var motPhotoBase64 = Request.Form["mot_photo_base64"].ToString();

        if (!string.IsNullOrEmpty(stuPhotoBase64))
        {
            ModelState.Remove("stu_photo");
        }

        if ((model.stu_photo == null || model.stu_photo.Length == 0) && string.IsNullOrEmpty(stuPhotoBase64))
        {
            ModelState.AddModelError("stu_photo", "Student Photograph is required.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.SavedStuPhoto = stuPhotoBase64;
            ViewBag.SavedFatPhoto = fatPhotoBase64;
            ViewBag.SavedMotPhoto = motPhotoBase64;
            if (chbox.Count > 0)
            {
                ViewBag.SelectedSubjectOption = chbox[0];
            }
            return View(model);
        }


        // Map optional subjects checkbox to sub1..sub6
        string checkedVal = chbox.Count > 0 ? chbox[0]! : string.Empty;
        GetSubjectMappings(model.stream, checkedVal, out string s1, out string s2, out string s3, out string s4, out string s5, out string s6);

        var registration = new Registration
        {
            reg_class = model.reg_class,
            email = model.email,
            contact_no = model.contact_no,
            first_nm = model.first_nm?.ToUpper().Trim() ?? string.Empty,
            middle_nm = model.middle_nm?.ToUpper().Trim() ?? string.Empty,
            last_nm = model.last_nm?.ToUpper().Trim() ?? string.Empty,
            dob = dobParsed,
            dob_no = model.dob_no ?? "NA",
            stu_age_no = model.stu_age_no?.ToUpper().Trim() ?? string.Empty,
            gender = model.gender,
            blood_grp = model.blood_grp,
            religion = model.religion,
            stu_caste = model.stu_caste,
            category = model.category,
            nationality = model.nationality,
            mother_tounge = model.mother_tounge,
            stu_aadhaar_no = model.stu_aadhaar_no ?? string.Empty,
            stu_spcial_need = model.stu_spcial_need,
            special_need_write = model.special_need_write ?? string.Empty,
            add_proff_doc = model.add_proff_doc,
            doc_det_write = model.doc_det_write ?? string.Empty,

            r_house_no = model.r_house_no,
            r_road_street = model.r_road_street,
            r_locality = model.r_locality,
            r_ps_po = model.r_ps_po,
            r_district = model.r_district,
            r_pin_code = model.r_pin_code,
            r_state = model.r_state,
            r_country = model.r_country,

            p_house_no = model.p_house_no ?? string.Empty,
            p_road_street = model.p_road_street ?? string.Empty,
            p_locality = model.p_locality ?? string.Empty,
            p_ps_po = model.p_ps_po ?? string.Empty,
            p_district = model.p_district ?? string.Empty,
            p_pin_code = model.p_pin_code ?? string.Empty,
            p_state = model.p_state ?? string.Empty,
            p_country = model.p_country ?? string.Empty,

            last_attended_sch = model.last_attended_sch,
            board = model.board,
            med_of_ins = model.med_of_ins,
            class_xi_percent = model.class_xi_percent,
            class_x_percent = model.class_x_percent,

            stream = model.stream,
            sub1 = s1,
            sub2 = s2,
            sub3 = s3,
            sub4 = s4,
            sub5 = s5,
            sub6 = s6,

            f_pre_nm = model.f_pre_nm,
            f_nm = model.f_nm?.ToUpper().Trim() ?? string.Empty,
            f_aadhaar_no = model.f_aadhaar_no ?? string.Empty,
            f_edu_quali = model.f_edu_quali ?? string.Empty,
            f_income = model.f_income,
            f_occupation = model.f_occupation,
            f_alumni = model.f_alumni,
            f_alumni_write = model.f_alumni_write ?? string.Empty,

            f_buss_firm = model.f_buss_firm ?? string.Empty,
            f_buss_type = model.f_buss_type ?? string.Empty,
            f_buss_shopkeeper = model.f_buss_shopkeeper ?? string.Empty,
            f_buss_ownership = model.f_buss_ownership ?? string.Empty,
            f_self_employed = model.f_self_employed ?? string.Empty,
            f_service_org = model.f_service_org ?? string.Empty,
            f_service_degi = model.f_service_degi ?? string.Empty,
            f_service_mob_no = model.f_service_mob_no ?? string.Empty,
            f_service_add = model.f_service_add ?? string.Empty,

            m_pre_nm = model.m_pre_nm,
            m_nm = model.m_nm?.ToUpper().Trim() ?? string.Empty,
            m_aadhaar_no = model.m_aadhaar_no ?? string.Empty,
            m_edu_quali = model.m_edu_quali ?? string.Empty,
            m_income = model.m_income ?? string.Empty,
            m_occupation = model.m_occupation,
            m_alumni = model.m_alumni,
            m_alumni_write = model.m_alumni_write ?? string.Empty,

            m_buss_firm = model.m_buss_firm ?? string.Empty,
            m_buss_type = model.m_buss_type ?? string.Empty,
            m_buss_shopkeeper = model.m_buss_shopkeeper ?? string.Empty,
            m_buss_ownership = model.m_buss_ownership ?? string.Empty,
            m_self_employed = model.m_self_employed ?? string.Empty,
            m_service_org = model.m_service_org ?? string.Empty,
            m_service_degi = model.m_service_degi ?? string.Empty,
            m_service_mob_no = model.m_service_mob_no ?? string.Empty,
            m_service_add = model.m_service_add ?? string.Empty,

            no_boy = model.no_boy ?? string.Empty,
            no_girl = model.no_girl ?? string.Empty,
            tot_child = model.tot_child ?? string.Empty,
            sibling_curr_studying = model.sibling_curr_studying,
            first_sibling_name = (model.siblings != null && model.siblings.Count > 0) ? model.siblings[0].Name?.ToUpper().Trim() ?? string.Empty : string.Empty,
            first_sibling_class = (model.siblings != null && model.siblings.Count > 0) ? model.siblings[0].Class?.ToUpper().Trim() ?? string.Empty : string.Empty,
            first_sibling_adm_no = (model.siblings != null && model.siblings.Count > 0) ? model.siblings[0].AdmissionNo?.ToUpper().Trim() ?? string.Empty : string.Empty,
            second_sibling_name = (model.siblings != null && model.siblings.Count > 1) ? model.siblings[1].Name?.ToUpper().Trim() ?? string.Empty : string.Empty,
            second_sibling_class = (model.siblings != null && model.siblings.Count > 1) ? model.siblings[1].Class?.ToUpper().Trim() ?? string.Empty : string.Empty,
            second_sibling_adm_no = (model.siblings != null && model.siblings.Count > 1) ? model.siblings[1].AdmissionNo?.ToUpper().Trim() ?? string.Empty : string.Empty,

            is_transport = model.is_transport,
            bus_distance_write = model.bus_distance_write ?? string.Empty,
            emp_no = model.emp_no ?? string.Empty,
            proficiency = model.proficiency,
            profincy_write = model.profincy_write ?? string.Empty,
            academic_performance = model.academic_performance,
            exemplary_textbox = model.exemplary_textbox ?? string.Empty,
            IsPaid = false,
            PaymentAmount = 1000.0,
            CreatedAt = DateTime.UtcNow
        };

        // File uploads conversion to binary
        if (model.stu_photo != null && model.stu_photo.Length > 0)
        {
            using (var ms = new MemoryStream())
            {
                await model.stu_photo.CopyToAsync(ms);
                registration.stu_photo = ms.ToArray();
            }
        }
        else if (!string.IsNullOrEmpty(stuPhotoBase64))
        {
            var base64Data = stuPhotoBase64.Contains(",") ? stuPhotoBase64.Substring(stuPhotoBase64.IndexOf(",") + 1) : stuPhotoBase64;
            registration.stu_photo = Convert.FromBase64String(base64Data);
        }

        if (model.fat_photo != null && model.fat_photo.Length > 0)
        {
            using (var ms = new MemoryStream())
            {
                await model.fat_photo.CopyToAsync(ms);
                registration.fat_photo = ms.ToArray();
            }
        }
        else if (!string.IsNullOrEmpty(fatPhotoBase64))
        {
            var base64Data = fatPhotoBase64.Contains(",") ? fatPhotoBase64.Substring(fatPhotoBase64.IndexOf(",") + 1) : fatPhotoBase64;
            registration.fat_photo = Convert.FromBase64String(base64Data);
        }

        if (model.mot_photo != null && model.mot_photo.Length > 0)
        {
            using (var ms = new MemoryStream())
            {
                await model.mot_photo.CopyToAsync(ms);
                registration.mot_photo = ms.ToArray();
            }
        }
        else if (!string.IsNullOrEmpty(motPhotoBase64))
        {
            var base64Data = motPhotoBase64.Contains(",") ? motPhotoBase64.Substring(motPhotoBase64.IndexOf(",") + 1) : motPhotoBase64;
            registration.mot_photo = Convert.FromBase64String(base64Data);
        }

        _context.Registrations.Add(registration);
        await _context.SaveChangesAsync();

        if (model.siblings != null && model.sibling_curr_studying == "YES")
        {
            foreach (var sib in model.siblings)
            {
                if (!string.IsNullOrEmpty(sib.Name))
                {
                    var siblingDetail = new SiblingDetail
                    {
                        RegistrationId = registration.Id,
                        Name = sib.Name?.ToUpper().Trim() ?? string.Empty,
                        Class = sib.Class?.ToUpper().Trim() ?? string.Empty,
                        AdmissionNo = sib.AdmissionNo?.ToUpper().Trim() ?? string.Empty
                    };
                    _context.SiblingDetails.Add(siblingDetail);
                }
            }
            await _context.SaveChangesAsync();
        }

        TempData["SuccessMessage"] = $"Registration for '{registration.first_nm} {registration.last_nm}' has been successfully initiated. Please complete the registration fee payment!";
        return RedirectToAction("Payment", new { id = registration.Id });
    }

    [HttpGet]
    public async Task<IActionResult> EditStudent(int id)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }
        var siblingsList = await _context.SiblingDetails
            .Where(s => s.RegistrationId == id)
            .ToListAsync();

        var opt = await _context.StreamSubjectOptions.FirstOrDefaultAsync(o => 
            o.StreamValue == registration.stream && 
            o.Sub1 == registration.sub1 &&
            o.Sub2 == registration.sub2 &&
            o.Sub3 == registration.sub3 &&
            o.Sub4 == registration.sub4 &&
            o.Sub5 == registration.sub5 &&
            o.Sub6 == registration.sub6);
        ViewBag.SelectedSubjectOption = opt?.OptionValue;

        var model = new RegistrationViewModel
        {
            reg_class = registration.reg_class,
            email = registration.email,
            contact_no = registration.contact_no,
            first_nm = registration.first_nm,
            middle_nm = registration.middle_nm,
            last_nm = registration.last_nm,
            dob = registration.dob.ToString("dd-MMM-yyyy"),
            dob_no = registration.dob_no,
            stu_age_no = registration.stu_age_no,
            gender = registration.gender,
            blood_grp = registration.blood_grp,
            religion = registration.religion,
            stu_caste = registration.stu_caste,
            category = registration.category,
            nationality = registration.nationality,
            mother_tounge = registration.mother_tounge,
            stu_aadhaar_no = registration.stu_aadhaar_no,
            stu_spcial_need = registration.stu_spcial_need,
            special_need_write = registration.special_need_write,
            add_proff_doc = registration.add_proff_doc,
            doc_det_write = registration.doc_det_write,
            r_house_no = registration.r_house_no,
            r_road_street = registration.r_road_street,
            r_locality = registration.r_locality,
            r_ps_po = registration.r_ps_po,
            r_district = registration.r_district,
            r_pin_code = registration.r_pin_code,
            r_state = registration.r_state,
            r_country = registration.r_country,
            p_house_no = registration.p_house_no,
            p_road_street = registration.p_road_street,
            p_locality = registration.p_locality,
            p_ps_po = registration.p_ps_po,
            p_district = registration.p_district,
            p_pin_code = registration.p_pin_code,
            p_state = registration.p_state,
            p_country = registration.p_country,
            last_attended_sch = registration.last_attended_sch,
            board = registration.board,
            med_of_ins = registration.med_of_ins,
            class_xi_percent = registration.class_xi_percent,
            class_x_percent = registration.class_x_percent,
            stream = registration.stream,
            sub1 = registration.sub1,
            sub2 = registration.sub2,
            sub3 = registration.sub3,
            sub4 = registration.sub4,
            sub5 = registration.sub5,
            sub6 = registration.sub6,
            f_pre_nm = registration.f_pre_nm,
            f_nm = registration.f_nm,
            f_aadhaar_no = registration.f_aadhaar_no,
            f_edu_quali = registration.f_edu_quali,
            f_income = registration.f_income,
            f_occupation = registration.f_occupation,
            f_alumni = registration.f_alumni,
            f_alumni_write = registration.f_alumni_write,
            f_buss_firm = registration.f_buss_firm,
            f_buss_type = registration.f_buss_type,
            f_buss_shopkeeper = registration.f_buss_shopkeeper,
            f_buss_ownership = registration.f_buss_ownership,
            f_self_employed = registration.f_self_employed,
            f_service_org = registration.f_service_org,
            f_service_degi = registration.f_service_degi,
            f_service_mob_no = registration.f_service_mob_no,
            f_service_add = registration.f_service_add,
            m_pre_nm = registration.m_pre_nm,
            m_nm = registration.m_nm,
            m_aadhaar_no = registration.m_aadhaar_no,
            m_edu_quali = registration.m_edu_quali,
            m_income = registration.m_income,
            m_occupation = registration.m_occupation,
            m_alumni = registration.m_alumni,
            m_alumni_write = registration.m_alumni_write,
            m_buss_firm = registration.m_buss_firm,
            m_buss_type = registration.m_buss_type,
            m_buss_shopkeeper = registration.m_buss_shopkeeper,
            m_buss_ownership = registration.m_buss_ownership,
            m_self_employed = registration.m_self_employed,
            m_service_org = registration.m_service_org,
            m_service_degi = registration.m_service_degi,
            m_service_mob_no = registration.m_service_mob_no,
            m_service_add = registration.m_service_add,
            no_boy = registration.no_boy,
            no_girl = registration.no_girl,
            tot_child = registration.tot_child,
            sibling_curr_studying = registration.sibling_curr_studying,
            first_sibling_name = registration.first_sibling_name,
            first_sibling_class = registration.first_sibling_class,
            first_sibling_adm_no = registration.first_sibling_adm_no,
            second_sibling_name = registration.second_sibling_name,
            second_sibling_class = registration.second_sibling_class,
            second_sibling_adm_no = registration.second_sibling_adm_no,
            is_transport = registration.is_transport,
            bus_distance_write = registration.bus_distance_write,
            emp_no = registration.emp_no,
            proficiency = registration.proficiency,
            profincy_write = registration.profincy_write,
            academic_performance = registration.academic_performance,
            exemplary_textbox = registration.exemplary_textbox,
            siblings = siblingsList.Select(s => new SiblingViewModel
            {
                Name = s.Name,
                Class = s.Class,
                AdmissionNo = s.AdmissionNo
            }).ToList()
        };

        if (registration.stu_photo != null && registration.stu_photo.Length > 0)
        {
            ViewBag.ExistingStuPhoto = Convert.ToBase64String(registration.stu_photo);
        }
        if (registration.fat_photo != null && registration.fat_photo.Length > 0)
        {
            ViewBag.ExistingFatPhoto = Convert.ToBase64String(registration.fat_photo);
        }
        if (registration.mot_photo != null && registration.mot_photo.Length > 0)
        {
            ViewBag.ExistingMotPhoto = Convert.ToBase64String(registration.mot_photo);
        }

        ViewBag.IsEdit = true;
        ViewBag.Id = id;

        return View("Register", model);
    }

    [HttpPost]
    public async Task<IActionResult> EditStudent(int id, RegistrationViewModel model)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }

        DateTime dobParsed = DateTime.Today.AddYears(-15);
        if (!string.IsNullOrEmpty(model.dob))
        {
            if (!DateTime.TryParseExact(model.dob, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dobParsed))
            {
                if (!DateTime.TryParseExact(model.dob, "dd-M-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dobParsed))
                {
                    DateTime.TryParse(model.dob, out dobParsed);
                }
            }
        }

        var chbox = Request.Form["chbox[]"];
        if (chbox.Count == 0)
        {
            ModelState.AddModelError("stream", "Optional Subject is required.");
        }

        // Validate Date of Birth: Student age must be minimum 14 years
        if (dobParsed.Date > DateTime.Today.AddYears(-14))
        {
            ModelState.AddModelError("dob", "Student age must be minimum 14 years (DOB must be on or before " + DateTime.Today.AddYears(-14).ToString("dd-MMM-yyyy") + ").");
        }

        // Validate Father Alumnus passing date (must be at least one year before student's DOB)
        if (model.f_alumni == "YES" && !string.IsNullOrEmpty(model.f_alumni_write))
        {
            DateTime fPassingDate;
            bool validDate = false;
            if (DateTime.TryParseExact(model.f_alumni_write, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParseExact(model.f_alumni_write, "dd-M-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParse(model.f_alumni_write, out fPassingDate))
            {
                validDate = true;
            }

            if (validDate)
            {
                if (fPassingDate.Date > dobParsed.AddYears(-1))
                {
                    ModelState.AddModelError("f_alumni_write", "Father's passing date must be at least one year before student's date of birth.");
                }
            }
            else
            {
                ModelState.AddModelError("f_alumni_write", "Invalid Father's passing date format.");
            }
        }

        // Validate Mother Alumna passing date (must be at least one year before student's DOB)
        if (model.m_alumni == "YES" && !string.IsNullOrEmpty(model.m_alumni_write))
        {
            DateTime mPassingDate;
            bool validDate = false;
            if (DateTime.TryParseExact(model.m_alumni_write, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out mPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParseExact(model.m_alumni_write, "dd-M-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out mPassingDate))
            {
                validDate = true;
            }
            else if (DateTime.TryParse(model.m_alumni_write, out mPassingDate))
            {
                validDate = true;
            }

            if (validDate)
            {
                if (mPassingDate.Date > dobParsed.AddYears(-1))
                {
                    ModelState.AddModelError("m_alumni_write", "Mother's passing date must be at least one year before student's date of birth.");
                }
            }
            else
            {
                ModelState.AddModelError("m_alumni_write", "Invalid Mother's passing date format.");
            }
        }

        // Validate unique email in database
        if (!string.IsNullOrEmpty(model.email))
        {
            var emailExists = await _context.Registrations.AnyAsync(r => r.email == model.email && r.Id != id);
            if (emailExists)
            {
                ModelState.AddModelError("email", "This Email Address is already registered.");
            }
        }

        // Validate unique phone number (contact_no) in database
        if (!string.IsNullOrEmpty(model.contact_no))
        {
            var phoneExists = await _context.Registrations.AnyAsync(r => r.contact_no == model.contact_no && r.Id != id);
            if (phoneExists)
            {
                ModelState.AddModelError("contact_no", "This Contact Number is already registered.");
            }
        }

        // Validate Student's Aadhaar uniqueness in the database
        if (!string.IsNullOrEmpty(model.stu_aadhaar_no))
        {
            var exists = await _context.Registrations.AnyAsync(r => r.stu_aadhaar_no == model.stu_aadhaar_no && r.Id != id);
            if (exists)
            {
                ModelState.AddModelError("stu_aadhaar_no", "This Student Aadhaar Number is already registered.");
            }
        }

        var cleanStuAadhaar = model.stu_aadhaar_no?.Trim() ?? string.Empty;
        var cleanFatAadhaar = model.f_aadhaar_no?.Trim() ?? string.Empty;
        var cleanMotAadhaar = model.m_aadhaar_no?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(cleanStuAadhaar))
        {
            if (cleanStuAadhaar == cleanFatAadhaar)
            {
                ModelState.AddModelError("f_aadhaar_no", "Student's Aadhaar cannot match Father's Aadhaar.");
            }
            if (cleanStuAadhaar == cleanMotAadhaar)
            {
                ModelState.AddModelError("m_aadhaar_no", "Student's Aadhaar cannot match Mother's Aadhaar.");
            }
        }
        if (!string.IsNullOrEmpty(cleanFatAadhaar) && cleanFatAadhaar == cleanMotAadhaar)
        {
            ModelState.AddModelError("m_aadhaar_no", "Father's Aadhaar cannot match Mother's Aadhaar.");
        }

        var stuPhotoBase64 = Request.Form["stu_photo_base64"].ToString();
        var fatPhotoBase64 = Request.Form["fat_photo_base64"].ToString();
        var motPhotoBase64 = Request.Form["mot_photo_base64"].ToString();

        if (registration.stu_photo != null && registration.stu_photo.Length > 0)
        {
            ModelState.Remove("stu_photo");
        }
        else if (!string.IsNullOrEmpty(stuPhotoBase64))
        {
            ModelState.Remove("stu_photo");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.IsEdit = true;
            ViewBag.Id = id;
            var opt = await _context.StreamSubjectOptions.FirstOrDefaultAsync(o => 
                o.StreamValue == model.stream && 
                o.Sub1 == model.sub1 &&
                o.Sub2 == model.sub2 &&
                o.Sub3 == model.sub3 &&
                o.Sub4 == model.sub4 &&
                o.Sub5 == model.sub5 &&
                o.Sub6 == model.sub6);
            ViewBag.SelectedSubjectOption = opt?.OptionValue;
            
            if (!string.IsNullOrEmpty(stuPhotoBase64)) ViewBag.SavedStuPhoto = stuPhotoBase64;
            else if (registration.stu_photo != null) ViewBag.ExistingStuPhoto = Convert.ToBase64String(registration.stu_photo);

            if (!string.IsNullOrEmpty(fatPhotoBase64)) ViewBag.SavedFatPhoto = fatPhotoBase64;
            else if (registration.fat_photo != null) ViewBag.ExistingFatPhoto = Convert.ToBase64String(registration.fat_photo);

            if (!string.IsNullOrEmpty(motPhotoBase64)) ViewBag.SavedMotPhoto = motPhotoBase64;
            else if (registration.mot_photo != null) ViewBag.ExistingMotPhoto = Convert.ToBase64String(registration.mot_photo);

            return View("Register", model);
        }

        string checkedVal = chbox.Count > 0 ? chbox[0]! : string.Empty;
        GetSubjectMappings(model.stream, checkedVal, out string s1, out string s2, out string s3, out string s4, out string s5, out string s6);

        registration.reg_class = model.reg_class;
        registration.email = model.email;
        registration.contact_no = model.contact_no;
        registration.first_nm = model.first_nm?.ToUpper().Trim() ?? string.Empty;
        registration.middle_nm = model.middle_nm?.ToUpper().Trim() ?? string.Empty;
        registration.last_nm = model.last_nm?.ToUpper().Trim() ?? string.Empty;
        registration.dob = dobParsed;
        registration.dob_no = model.dob_no ?? "NA";
        registration.stu_age_no = model.stu_age_no?.ToUpper().Trim() ?? string.Empty;
        registration.gender = model.gender;
        registration.blood_grp = model.blood_grp;
        registration.religion = model.religion;
        registration.stu_caste = model.stu_caste;
        registration.category = model.category;
        registration.nationality = model.nationality;
        registration.mother_tounge = model.mother_tounge;
        registration.stu_aadhaar_no = model.stu_aadhaar_no ?? string.Empty;
        registration.stu_spcial_need = model.stu_spcial_need;
        registration.special_need_write = model.special_need_write ?? string.Empty;
        registration.add_proff_doc = model.add_proff_doc;
        registration.doc_det_write = model.doc_det_write ?? string.Empty;

        registration.r_house_no = model.r_house_no;
        registration.r_road_street = model.r_road_street;
        registration.r_locality = model.r_locality;
        registration.r_ps_po = model.r_ps_po;
        registration.r_district = model.r_district;
        registration.r_pin_code = model.r_pin_code;
        registration.r_state = model.r_state;
        registration.r_country = model.r_country;

        registration.p_house_no = model.p_house_no ?? string.Empty;
        registration.p_road_street = model.p_road_street ?? string.Empty;
        registration.p_locality = model.p_locality ?? string.Empty;
        registration.p_ps_po = model.p_ps_po ?? string.Empty;
        registration.p_district = model.p_district ?? string.Empty;
        registration.p_pin_code = model.p_pin_code ?? string.Empty;
        registration.p_state = model.p_state ?? string.Empty;
        registration.p_country = model.p_country ?? string.Empty;

        registration.last_attended_sch = model.last_attended_sch;
        registration.board = model.board;
        registration.med_of_ins = model.med_of_ins;
        registration.class_xi_percent = model.class_xi_percent;
        registration.class_x_percent = model.class_x_percent;

        registration.stream = model.stream;
        registration.sub1 = s1;
        registration.sub2 = s2;
        registration.sub3 = s3;
        registration.sub4 = s4;
        registration.sub5 = s5;
        registration.sub6 = s6;

        registration.f_pre_nm = model.f_pre_nm;
        registration.f_nm = model.f_nm?.ToUpper().Trim() ?? string.Empty;
        registration.f_aadhaar_no = model.f_aadhaar_no ?? string.Empty;
        registration.f_edu_quali = model.f_edu_quali ?? string.Empty;
        registration.f_income = model.f_income;
        registration.f_occupation = model.f_occupation;
        registration.f_alumni = model.f_alumni;
        registration.f_alumni_write = model.f_alumni_write ?? string.Empty;

        registration.f_buss_firm = model.f_buss_firm ?? string.Empty;
        registration.f_buss_type = model.f_buss_type ?? string.Empty;
        registration.f_buss_shopkeeper = model.f_buss_shopkeeper ?? string.Empty;
        registration.f_buss_ownership = model.f_buss_ownership ?? string.Empty;
        registration.f_self_employed = model.f_self_employed ?? string.Empty;
        registration.f_service_org = model.f_service_org ?? string.Empty;
        registration.f_service_degi = model.f_service_degi ?? string.Empty;
        registration.f_service_mob_no = model.f_service_mob_no ?? string.Empty;
        registration.f_service_add = model.f_service_add ?? string.Empty;

        registration.m_pre_nm = model.m_pre_nm;
        registration.m_nm = model.m_nm?.ToUpper().Trim() ?? string.Empty;
        registration.m_aadhaar_no = model.m_aadhaar_no ?? string.Empty;
        registration.m_edu_quali = model.m_edu_quali ?? string.Empty;
        registration.m_income = model.m_income ?? string.Empty;
        registration.m_occupation = model.m_occupation;
        registration.m_alumni = model.m_alumni;
        registration.m_alumni_write = model.m_alumni_write ?? string.Empty;

        registration.m_buss_firm = model.m_buss_firm ?? string.Empty;
        registration.m_buss_type = model.m_buss_type ?? string.Empty;
        registration.m_buss_shopkeeper = model.m_buss_shopkeeper ?? string.Empty;
        registration.m_buss_ownership = model.m_buss_ownership ?? string.Empty;
        registration.m_self_employed = model.m_self_employed ?? string.Empty;
        registration.m_service_org = model.m_service_org ?? string.Empty;
        registration.m_service_degi = model.m_service_degi ?? string.Empty;
        registration.m_service_mob_no = model.m_service_mob_no ?? string.Empty;
        registration.m_service_add = model.m_service_add ?? string.Empty;

        registration.no_boy = model.no_boy ?? string.Empty;
        registration.no_girl = model.no_girl ?? string.Empty;
        registration.tot_child = model.tot_child ?? string.Empty;
        registration.sibling_curr_studying = model.sibling_curr_studying;
        registration.first_sibling_name = (model.siblings != null && model.siblings.Count > 0) ? model.siblings[0].Name?.ToUpper().Trim() ?? string.Empty : string.Empty;
        registration.first_sibling_class = (model.siblings != null && model.siblings.Count > 0) ? model.siblings[0].Class?.ToUpper().Trim() ?? string.Empty : string.Empty;
        registration.first_sibling_adm_no = (model.siblings != null && model.siblings.Count > 0) ? model.siblings[0].AdmissionNo?.ToUpper().Trim() ?? string.Empty : string.Empty;
        registration.second_sibling_name = (model.siblings != null && model.siblings.Count > 1) ? model.siblings[1].Name?.ToUpper().Trim() ?? string.Empty : string.Empty;
        registration.second_sibling_class = (model.siblings != null && model.siblings.Count > 1) ? model.siblings[1].Class?.ToUpper().Trim() ?? string.Empty : string.Empty;
        registration.second_sibling_adm_no = (model.siblings != null && model.siblings.Count > 1) ? model.siblings[1].AdmissionNo?.ToUpper().Trim() ?? string.Empty : string.Empty;

        registration.is_transport = model.is_transport;
        registration.bus_distance_write = model.bus_distance_write ?? string.Empty;
        registration.emp_no = model.emp_no ?? string.Empty;
        registration.proficiency = model.proficiency;
        registration.profincy_write = model.profincy_write ?? string.Empty;
        registration.academic_performance = model.academic_performance;
        registration.exemplary_textbox = model.exemplary_textbox ?? string.Empty;

        if (model.stu_photo != null && model.stu_photo.Length > 0)
        {
            using (var ms = new MemoryStream())
            {
                await model.stu_photo.CopyToAsync(ms);
                registration.stu_photo = ms.ToArray();
            }
        }
        else if (!string.IsNullOrEmpty(stuPhotoBase64))
        {
            var base64Data = stuPhotoBase64.Contains(",") ? stuPhotoBase64.Substring(stuPhotoBase64.IndexOf(",") + 1) : stuPhotoBase64;
            registration.stu_photo = Convert.FromBase64String(base64Data);
        }

        if (model.fat_photo != null && model.fat_photo.Length > 0)
        {
            using (var ms = new MemoryStream())
            {
                await model.fat_photo.CopyToAsync(ms);
                registration.fat_photo = ms.ToArray();
            }
        }
        else if (!string.IsNullOrEmpty(fatPhotoBase64))
        {
            var base64Data = fatPhotoBase64.Contains(",") ? fatPhotoBase64.Substring(fatPhotoBase64.IndexOf(",") + 1) : fatPhotoBase64;
            registration.fat_photo = Convert.FromBase64String(base64Data);
        }

        if (model.mot_photo != null && model.mot_photo.Length > 0)
        {
            using (var ms = new MemoryStream())
            {
                await model.mot_photo.CopyToAsync(ms);
                registration.mot_photo = ms.ToArray();
            }
        }
        else if (!string.IsNullOrEmpty(motPhotoBase64))
        {
            var base64Data = motPhotoBase64.Contains(",") ? motPhotoBase64.Substring(motPhotoBase64.IndexOf(",") + 1) : motPhotoBase64;
            registration.mot_photo = Convert.FromBase64String(base64Data);
        }

        var existingSiblings = await _context.SiblingDetails.Where(s => s.RegistrationId == id).ToListAsync();
        _context.SiblingDetails.RemoveRange(existingSiblings);

        if (model.siblings != null && model.sibling_curr_studying == "YES")
        {
            foreach (var sib in model.siblings)
            {
                if (!string.IsNullOrEmpty(sib.Name))
                {
                    var siblingDetail = new SiblingDetail
                    {
                        RegistrationId = registration.Id,
                        Name = sib.Name?.ToUpper().Trim() ?? string.Empty,
                        Class = sib.Class?.ToUpper().Trim() ?? string.Empty,
                        AdmissionNo = sib.AdmissionNo?.ToUpper().Trim() ?? string.Empty
                    };
                    _context.SiblingDetails.Add(siblingDetail);
                }
            }
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Registration for '{registration.first_nm} {registration.last_nm}' has been successfully updated!";
        return RedirectToAction("Admin");
    }

    [HttpPost]
    public async Task<IActionResult> ManagePayment(int id, bool isPaid, string? txnId, string? paymentDateStr, double? paymentAmount)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }

        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }

        registration.IsPaid = isPaid;
        if (isPaid)
        {
            registration.PaymentTxnId = string.IsNullOrWhiteSpace(txnId) 
                ? "TXN-ADMIN-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper() 
                : txnId.Trim();
            
            if (DateTime.TryParse(paymentDateStr, out var parsedDate))
            {
                registration.PaymentDate = parsedDate.AddHours(-5.5); // Convert IST input to UTC
            }
            else
            {
                registration.PaymentDate = DateTime.UtcNow;
            }
            
            registration.PaymentAmount = (paymentAmount ?? 0) > 0 ? (paymentAmount ?? 0) : 1000.0;
        }
        else
        {
            registration.PaymentTxnId = null;
            registration.PaymentDate = null;
            registration.PaymentAmount = 0.0;
        }

        _context.Registrations.Update(registration);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Payment details for '{registration.first_nm} {registration.last_nm}' have been successfully updated!";
        return RedirectToAction("Admin");
    }


    [HttpGet]
    public async Task<IActionResult> Success(int id)
    {
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }
        if (!registration.IsPaid)
        {
            return RedirectToAction("Payment", new { id = registration.Id });
        }
        ViewBag.Siblings = await _context.SiblingDetails
            .Where(s => s.RegistrationId == id)
            .ToListAsync();
        return View(registration);
    }

    [HttpGet]
    public async Task<IActionResult> Payment(int id)
    {
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }
        if (registration.IsPaid)
        {
            return RedirectToAction("Success", new { id = registration.Id });
        }
        return View(registration);
    }

    [HttpPost]
    public async Task<IActionResult> ProcessPayment(int id)
    {
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return Json(new { success = false, message = "Registration details not found." });
        }

        // Generate a random mock transaction ID
        string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        string txnId = "TXN-DAVB-" + new string(Enumerable.Repeat(chars, 10)
            .Select(s => s[random.Next(s.Length)]).ToArray());

        registration.IsPaid = true;
        registration.PaymentTxnId = txnId;
        registration.PaymentDate = DateTime.UtcNow;
        registration.PaymentAmount = 1000.0;

        _context.Registrations.Update(registration);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Registration for '{registration.first_nm} {registration.last_nm}' has been successfully completed and fee payment verified!";
        return Json(new { success = true, redirectUrl = Url.Action("Success", new { id = registration.Id }) });
    }

    [HttpGet]
    public async Task<IActionResult> PaymentReceipt(int id)
    {
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }
        if (!registration.IsPaid)
        {
            return RedirectToAction("Payment", new { id = registration.Id });
        }
        return View(registration);
    }

    [HttpGet]
    public async Task<IActionResult> IDCard(int id)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }
        var registration = await _context.Registrations.FindAsync(id);
        if (registration == null)
        {
            return NotFound();
        }
        return View(registration);
    }

    [HttpGet]
    public async Task<IActionResult> Admin(string? stream, string? classFilter, string? location, string? paymentStatus, string? searchTerm, int page = 1)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }

        var regStatusSetting = _context.PortalSettings.FirstOrDefault(s => s.SettingKey == "RegistrationStatus")?.SettingValue ?? "Open";
        ViewBag.RegistrationStatus = regStatusSetting;

        IQueryable<Registration> query = _context.Registrations;

        if (!string.IsNullOrEmpty(stream))
        {
            query = query.Where(r => r.stream == stream);
        }

        if (!string.IsNullOrEmpty(classFilter))
        {
            query = query.Where(r => r.reg_class == classFilter);
        }

        if (!string.IsNullOrEmpty(location))
        {
            query = query.Where(r => r.r_district.Contains(location) 
                                  || r.r_locality.Contains(location) 
                                  || r.r_state.Contains(location)
                                  || r.p_district.Contains(location)
                                  || r.p_locality.Contains(location)
                                  || r.p_state.Contains(location));
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(r => r.email.Contains(searchTerm) || r.contact_no.Contains(searchTerm));
        }

        if (!string.IsNullOrEmpty(paymentStatus))
        {
            if (paymentStatus == "Paid")
            {
                query = query.Where(r => r.IsPaid);
            }
            else if (paymentStatus == "Unpaid")
            {
                query = query.Where(r => !r.IsPaid);
            }
        }

        // Pagination calculations
        var totalFilteredCount = await query.CountAsync();
        var pageSize = 10;
        
        if (page < 1)
        {
            page = 1;
        }
        
        var totalPages = (int)Math.Ceiling((double)totalFilteredCount / pageSize);
        if (totalPages < 1) 
        {
            totalPages = 1;
        }
        
        if (page > totalPages)
        {
            page = totalPages;
        }

        var list = await query.OrderByDescending(r => r.CreatedAt)
                              .Skip((page - 1) * pageSize)
                              .Take(pageSize)
                              .ToListAsync();

        // Get filter options from DB
        ViewBag.Streams = await _context.Registrations.Select(r => r.stream).Distinct().ToListAsync();
        ViewBag.Classes = await _context.Registrations.Select(r => r.reg_class).Distinct().ToListAsync();

        // Count stats
        ViewBag.TotalCount = await _context.Registrations.CountAsync();
        ViewBag.PcmCount = await _context.Registrations.CountAsync(r => r.stream == "1" || r.stream.Contains("PCM"));
        ViewBag.PcbCount = await _context.Registrations.CountAsync(r => r.stream == "2" || r.stream.Contains("PCB"));
        ViewBag.CommerceCount = await _context.Registrations.CountAsync(r => r.stream == "3" || r.stream.Contains("COMMERCE"));
        ViewBag.ArtsCount = await _context.Registrations.CountAsync(r => r.stream == "4" || r.stream.Contains("ARTS"));

        // Fee collection stats
        ViewBag.TotalFeesCollected = await _context.Registrations.Where(r => r.IsPaid).SumAsync(r => r.PaymentAmount);
        ViewBag.PaidCount = await _context.Registrations.CountAsync(r => r.IsPaid);
        ViewBag.PendingPaymentCount = await _context.Registrations.CountAsync(r => !r.IsPaid);

        // Pagination Viewbag
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalFilteredCount = totalFilteredCount;
        ViewBag.HasPreviousPage = page > 1;
        ViewBag.HasNextPage = page < totalPages;

        // Selected filter values
        ViewBag.SelectedStream = stream;
        ViewBag.SelectedClass = classFilter;
        ViewBag.SelectedLocation = location;
        ViewBag.SelectedPaymentStatus = paymentStatus;
        ViewBag.SelectedSearchTerm = searchTerm;

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> ExportToExcel(string? stream, string? classFilter, string? location, string? paymentStatus, string? ids, string? searchTerm)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }

        IQueryable<Registration> query = _context.Registrations;

        if (!string.IsNullOrEmpty(ids))
        {
            var idList = ids.Split(',').Select(int.Parse).ToList();
            query = query.Where(r => idList.Contains(r.Id));
        }
        else
        {
            if (!string.IsNullOrEmpty(stream))
            {
                query = query.Where(r => r.stream == stream);
            }

            if (!string.IsNullOrEmpty(classFilter))
            {
                query = query.Where(r => r.reg_class == classFilter);
            }

            if (!string.IsNullOrEmpty(location))
            {
                query = query.Where(r => r.r_district.Contains(location) 
                                      || r.r_locality.Contains(location) 
                                      || r.r_state.Contains(location)
                                      || r.p_district.Contains(location)
                                      || r.p_locality.Contains(location)
                                      || r.p_state.Contains(location));
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(r => r.email.Contains(searchTerm) || r.contact_no.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(paymentStatus))
            {
                if (paymentStatus == "Paid")
                {
                    query = query.Where(r => r.IsPaid);
                }
                else if (paymentStatus == "Unpaid")
                {
                    query = query.Where(r => !r.IsPaid);
                }
            }
        }

        var list = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Applicants");

            var headers = new string[]
            {
                "Reg ID", "Reg Date", "Applied Class", "Stream Choice", "First Name", "Middle Name", "Last Name",
                "Email", "Contact No", "Date of Birth", "Birth Cert No", "Age (in words)", "Gender", "Blood Group",
                "Religion", "Caste", "Category", "EMP/PL No (If Employee)", "Nationality", "Mother Tongue", "Student Aadhaar",
                "Special Need?", "Special Need Detail", "Address Proof Doc", "Doc Detail",
                "Res House No", "Res Road/Street", "Res Locality", "Res P.S./P.O.", "Res District", "Res Pin Code", "Res State", "Res Country",
                "Perm House No", "Perm Road/Street", "Perm Locality", "Perm P.S./P.O.", "Perm District", "Perm Pin Code", "Perm State", "Perm Country",
                "Prev School", "Prev Board", "Medium of Instruction", "Class IX %", "Class X %",
                "Subject 1", "Subject 2", "Subject 3", "Subject 4", "Subject 5", "Subject 6",
                "Father Name", "Father Aadhaar", "Father Education", "Father Occupation", "Father Income", "Father Alumni Status",
                "Father Business Firm", "Father Business Type", "Father Shop Name", "Father Business Ownership", "Father Self Employed",
                "Father Org Name", "Father Designation", "Father Office Mobile", "Father Office Address",
                "Mother Name", "Mother Aadhaar", "Mother Education", "Mother Occupation", "Mother Income", "Mother Alumni Status",
                "Mother Business Firm", "Mother Business Type", "Mother Shop Name", "Mother Business Ownership", "Mother Self Employed",
                "Mother Org Name", "Mother Designation", "Mother Office Mobile", "Mother Office Address",
                "No of Boys", "No of Girls", "Total Children", "DAV Sibling?",
                "Sibling 1 Name", "Sibling 1 Class", "Sibling 1 Adm No",
                "Sibling 2 Name", "Sibling 2 Class", "Sibling 2 Adm No",
                "Transport Needed?", "Bus Stop/Distance",
                "Proficiency details", "Exemplary Academics Details",
                "Payment Status", "Transaction ID", "Payment Date", "Amount Paid"
            };

            for (int col = 0; col < headers.Length; col++)
            {
                var cell = worksheet.Cell(1, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0759df");
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            int row = 2;
            foreach (var item in list)
            {
                string mappedStream = item.stream switch
                {
                    "1" => "Science (PCM)",
                    "2" => "Science (PCB)",
                    "3" => "Commerce",
                    "4" => "Arts",
                    _ => item.stream ?? ""
                };

                string addressProofDoc = item.add_proff_doc switch
                {
                    "1" => "Aadhaar Card",
                    "2" => "Voter ID Card",
                    "3" => "Postpaid Mobile Bill",
                    "4" => "Electricity Bill",
                    "5" => "Passport",
                    "6" => "Gas Connection",
                    "7" => "Ration Card",
                    _ => "Other Document"
                };

                string fatherOcc = item.f_occupation switch
                {
                    "1" => "BUSINESS",
                    "2" => "SERVICE",
                    "3" => "PROFESSIONAL",
                    _ => item.f_occupation ?? ""
                };

                string motherOcc = item.m_occupation switch
                {
                    "1" => "BUSINESS",
                    "2" => "SERVICE",
                    "3" => "PROFESSIONAL",
                    "4" => "HOME MAKER",
                    _ => item.m_occupation ?? ""
                };

                worksheet.Cell(row, 1).Value = item.Id.ToString("D5");
                worksheet.Cell(row, 2).Value = item.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 3).Value = item.reg_class;
                worksheet.Cell(row, 4).Value = mappedStream;
                worksheet.Cell(row, 5).Value = item.first_nm;
                worksheet.Cell(row, 6).Value = item.middle_nm;
                worksheet.Cell(row, 7).Value = item.last_nm;
                worksheet.Cell(row, 8).Value = item.email;
                worksheet.Cell(row, 9).Value = item.contact_no;
                worksheet.Cell(row, 10).Value = item.dob.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 11).Value = item.dob_no;
                worksheet.Cell(row, 12).Value = item.stu_age_no;
                worksheet.Cell(row, 13).Value = item.gender;
                worksheet.Cell(row, 14).Value = item.blood_grp;
                worksheet.Cell(row, 15).Value = item.religion;
                worksheet.Cell(row, 16).Value = item.stu_caste;
                worksheet.Cell(row, 17).Value = item.category;
                worksheet.Cell(row, 18).Value = item.emp_no;
                worksheet.Cell(row, 19).Value = item.nationality;
                worksheet.Cell(row, 20).Value = item.mother_tounge;
                worksheet.Cell(row, 21).Value = item.stu_aadhaar_no;
                worksheet.Cell(row, 22).Value = item.stu_spcial_need;
                worksheet.Cell(row, 23).Value = item.special_need_write;
                worksheet.Cell(row, 24).Value = addressProofDoc;
                worksheet.Cell(row, 25).Value = item.doc_det_write;

                worksheet.Cell(row, 26).Value = item.r_house_no;
                worksheet.Cell(row, 27).Value = item.r_road_street;
                worksheet.Cell(row, 28).Value = item.r_locality;
                worksheet.Cell(row, 29).Value = item.r_ps_po;
                worksheet.Cell(row, 30).Value = item.r_district;
                worksheet.Cell(row, 31).Value = item.r_pin_code;
                worksheet.Cell(row, 32).Value = item.r_state;
                worksheet.Cell(row, 33).Value = item.r_country;

                bool isSameAddress = string.IsNullOrEmpty(item.p_house_no) || item.p_house_no == "NA" || 
                                     (item.p_house_no == item.r_house_no && item.p_locality == item.r_locality);
                worksheet.Cell(row, 34).Value = isSameAddress ? "Same as Residential" : item.p_house_no;
                worksheet.Cell(row, 35).Value = isSameAddress ? "Same as Residential" : item.p_road_street;
                worksheet.Cell(row, 36).Value = isSameAddress ? "Same as Residential" : item.p_locality;
                worksheet.Cell(row, 37).Value = isSameAddress ? "Same as Residential" : item.p_ps_po;
                worksheet.Cell(row, 38).Value = isSameAddress ? "Same as Residential" : item.p_district;
                worksheet.Cell(row, 39).Value = isSameAddress ? "Same as Residential" : item.p_pin_code;
                worksheet.Cell(row, 40).Value = isSameAddress ? "Same as Residential" : item.p_state;
                worksheet.Cell(row, 41).Value = isSameAddress ? "Same as Residential" : item.p_country;

                worksheet.Cell(row, 42).Value = item.last_attended_sch;
                worksheet.Cell(row, 43).Value = item.board;
                worksheet.Cell(row, 44).Value = item.med_of_ins;
                worksheet.Cell(row, 45).Value = item.class_xi_percent;
                worksheet.Cell(row, 46).Value = item.class_x_percent;

                worksheet.Cell(row, 47).Value = item.sub1;
                worksheet.Cell(row, 48).Value = item.sub2;
                worksheet.Cell(row, 49).Value = item.sub3;
                worksheet.Cell(row, 50).Value = item.sub4;
                worksheet.Cell(row, 51).Value = item.sub5;
                worksheet.Cell(row, 52).Value = item.sub6;

                worksheet.Cell(row, 53).Value = $"{item.f_pre_nm} {item.f_nm}".Trim();
                worksheet.Cell(row, 54).Value = item.f_aadhaar_no;
                worksheet.Cell(row, 55).Value = item.f_edu_quali;
                worksheet.Cell(row, 56).Value = fatherOcc;
                worksheet.Cell(row, 57).Value = item.f_income;
                worksheet.Cell(row, 58).Value = $"{item.f_alumni} {(string.IsNullOrEmpty(item.f_alumni_write) ? "" : $"({item.f_alumni_write})")}".Trim();
                worksheet.Cell(row, 59).Value = item.f_buss_firm;
                worksheet.Cell(row, 60).Value = item.f_buss_type;
                worksheet.Cell(row, 61).Value = item.f_buss_shopkeeper;
                worksheet.Cell(row, 62).Value = item.f_buss_ownership;
                worksheet.Cell(row, 63).Value = item.f_self_employed;
                worksheet.Cell(row, 64).Value = item.f_service_org;
                worksheet.Cell(row, 65).Value = item.f_service_degi;
                worksheet.Cell(row, 66).Value = item.f_service_mob_no;
                worksheet.Cell(row, 67).Value = item.f_service_add;

                worksheet.Cell(row, 68).Value = $"{item.m_pre_nm} {item.m_nm}".Trim();
                worksheet.Cell(row, 69).Value = item.m_aadhaar_no;
                worksheet.Cell(row, 70).Value = item.m_edu_quali;
                worksheet.Cell(row, 71).Value = motherOcc;
                worksheet.Cell(row, 72).Value = item.m_income;
                worksheet.Cell(row, 73).Value = $"{item.m_alumni} {(string.IsNullOrEmpty(item.m_alumni_write) ? "" : $"({item.m_alumni_write})")}".Trim();
                worksheet.Cell(row, 74).Value = item.m_buss_firm;
                worksheet.Cell(row, 75).Value = item.m_buss_type;
                worksheet.Cell(row, 76).Value = item.m_buss_shopkeeper;
                worksheet.Cell(row, 77).Value = item.m_buss_ownership;
                worksheet.Cell(row, 78).Value = item.m_self_employed;
                worksheet.Cell(row, 79).Value = item.m_service_org;
                worksheet.Cell(row, 80).Value = item.m_service_degi;
                worksheet.Cell(row, 81).Value = item.m_service_mob_no;
                worksheet.Cell(row, 82).Value = item.m_service_add;

                worksheet.Cell(row, 83).Value = item.no_boy;
                worksheet.Cell(row, 84).Value = item.no_girl;
                worksheet.Cell(row, 85).Value = item.tot_child;
                worksheet.Cell(row, 86).Value = item.sibling_curr_studying;
                worksheet.Cell(row, 87).Value = item.first_sibling_name;
                worksheet.Cell(row, 88).Value = item.first_sibling_class;
                worksheet.Cell(row, 89).Value = item.first_sibling_adm_no;
                worksheet.Cell(row, 90).Value = item.second_sibling_name;
                worksheet.Cell(row, 91).Value = item.second_sibling_class;
                worksheet.Cell(row, 92).Value = item.second_sibling_adm_no;

                worksheet.Cell(row, 93).Value = item.is_transport;
                worksheet.Cell(row, 94).Value = item.bus_distance_write;

                worksheet.Cell(row, 95).Value = $"{item.proficiency} {(string.IsNullOrEmpty(item.profincy_write) ? "" : $"({item.profincy_write})")}".Trim();
                worksheet.Cell(row, 96).Value = $"{item.academic_performance} {(string.IsNullOrEmpty(item.exemplary_textbox) ? "" : $"({item.exemplary_textbox})")}".Trim();

                worksheet.Cell(row, 97).Value = item.IsPaid ? "Paid" : "Unpaid";
                worksheet.Cell(row, 98).Value = item.PaymentTxnId ?? "—";
                worksheet.Cell(row, 99).Value = item.PaymentDate?.ToString("yyyy-MM-dd HH:mm") ?? "—";
                worksheet.Cell(row, 100).Value = item.PaymentAmount;

                row++;
            }

            worksheet.Columns().AdjustToContents();

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"Student_Registrations_{timestamp}.xlsx";

            using (var streamOutput = new MemoryStream())
            {
                workbook.SaveAs(streamOutput);
                var content = streamOutput.ToArray();
                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
    }


    [HttpPost]
    public async Task<IActionResult> DeleteRegistration(int id)
    {
        var reg = await _context.Registrations.FindAsync(id);
        if (reg != null)
        {
            _context.Registrations.Remove(reg);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Registration for '{reg.first_nm} {reg.last_nm}' was successfully deleted.";
        }
        return RedirectToAction("Admin");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSelectedRegistrations(string ids)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return RedirectToAction("Index");
        }
        if (!string.IsNullOrEmpty(ids))
        {
            var idList = ids.Split(',').Select(int.Parse).ToList();
            var regs = await _context.Registrations.Where(r => idList.Contains(r.Id)).ToListAsync();
            if (regs.Any())
            {
                _context.Registrations.RemoveRange(regs);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Successfully deleted {regs.Count} selected registration(s).";
            }
        }
        return RedirectToAction("Admin");
    }

    [HttpGet]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("AdminSession");
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult GetFatAlumni(string? val = null)
    {
        var valueAttr = !string.IsNullOrEmpty(val) && val != "NA" ? $"value='{val}'" : "";
        return Content($@"
            <div class='col-sm-12'>
                <div class='form-group'>
                    <label>Father Alumnus Passing Date <span>*</span></label>
                    <input type='text' class='form-control datepicker' name='f_alumni_write' id='f_alumni_write' placeholder='Select Date' {valueAttr} required>
                </div>		
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetMotAlumni(string? val = null)
    {
        var valueAttr = !string.IsNullOrEmpty(val) && val != "NA" ? $"value='{val}'" : "";
        return Content($@"
            <div class='col-sm-12'>
                <div class='form-group'>
                    <label>Mother Alumna Passing Date <span>*</span></label>
                    <input type='text' class='form-control datepicker' name='m_alumni_write' id='m_alumni_write' placeholder='Select Date' {valueAttr} required>
                </div>		
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetDocDet(int docType)
    {
        if (docType == 1) // Aadhaar
        {
            return Content(@"
                <div class='form-group'>
                    <label>Aadhaar Number <span>*</span></label>
                    <input type='number' class='form-control' name='doc_det_write' id='doc_det_write' onkeypress='if(this.value.length==12) { return false;}' min='0' onchange='no_validate(12,this)' required>
                </div>
            ", "text/html");
        }
        else
        {
            return Content(@"
                <div class='form-group'>
                    <label>Document Number <span>*</span></label>
                    <input type='text' class='form-control' name='doc_det_write' id='doc_det_write' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46 || event.charCode >= 48 && event.charCode <= 57' required>
                </div>
            ", "text/html");
        }
    }

    [HttpGet]
    public IActionResult GetCat()
    {
        return Content(@"
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>EMP NO./PL NO. <span>*</span></label>
                    <input type='text' class='form-control' name='emp_no' id='emp_no' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46 || event.charCode >= 48 && event.charCode <= 57' required title='Only son/daughter of the employee will be beneficiaries'>
                </div>		
            </div>
        ", "text/html");
    }

    [HttpGet]
    public async Task<IActionResult> CheckAadhaarUnique(string aadhaar, int? excludeId = null)
    {
        if (string.IsNullOrEmpty(aadhaar))
        {
            return Json(new { unique = true });
        }
        var exists = await _context.Registrations.AnyAsync(r => r.stu_aadhaar_no == aadhaar && (!excludeId.HasValue || r.Id != excludeId.Value));
        return Json(new { unique = !exists });
    }


    [HttpGet]
    public IActionResult GetSpecialNeed()
    {
        return Content(@"
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>Mention the Type of Special Need <span>*</span></label>
                    <input type='text' class='form-control' name='special_need_write' id='special_need_write' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>		
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetSiblingDet()
    {
        return Content(@"
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>First Sibling's Name <span>*</span></label>
                    <input type='text' class='form-control' name='first_sibling_name' id='first_sibling_name' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>
            </div>
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>First Sibling's Class <span>*</span></label>
                    <input type='text' class='form-control' name='first_sibling_class' id='first_sibling_class' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>
            </div>
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>First Sibling's Admission No. <span>*</span></label>
                    <input type='text' class='form-control' name='first_sibling_adm_no' id='first_sibling_adm_no' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46 || event.charCode >= 48 && event.charCode <= 57' required>
                </div>
            </div>
            
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>Second Sibling's Name <span>*</span></label>
                    <input type='text' class='form-control' name='second_sibling_name' id='second_sibling_name' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>
            </div>
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>Second Sibling's Class <span>*</span></label>
                    <input type='text' class='form-control' name='second_sibling_class' id='second_sibling_class' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>
            </div>
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>Second Sibling's Admission No. <span>*</span></label>
                    <input type='text' class='form-control' name='second_sibling_adm_no' id='second_sibling_adm_no' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46 || event.charCode >= 48 && event.charCode <= 57' required>
                </div>
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetBusDistance()
    {
        return Content(@"
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>Bus Stop / Distance <span>*</span></label>
                    <input type='text' class='form-control' name='bus_distance_write' id='bus_distance_write' required>
                </div>
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetProfincy()
    {
        return Content(@"
            <div class='col-sm-4'>
                <div class='form-group'>
                    <label>Proficiency in Sports/Music/Arts <span>*</span></label>
                    <input type='text' class='form-control' name='profincy_write' id='profincy_write' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>		
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetExemplary()
    {
        return Content(@"
            <div class='col-sm-6'>
                <div class='form-group'>
                    <label>Exemplary Academic Performance Details <span>*</span></label>
                    <input type='text' class='form-control' name='exemplary_textbox' id='exemplary_textbox' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                </div>		
            </div>
        ", "text/html");
    }

    [HttpGet]
    public IActionResult GetStrmSubj(int stream)
    {
        var streamVal = stream.ToString();
        var options = _context.StreamSubjectOptions
            .Where(o => o.StreamValue == streamVal)
            .ToList()
            .OrderBy(o => int.TryParse(o.OptionValue, out var val) ? val : 0)
            .ToList();

        if (!options.Any())
        {
            return Content("");
        }

        var firstOpt = options.First();
        var mandatory = firstOpt.MandatorySubjects;
        var label = firstOpt.SubjectChoiceLabel;

        var sb = new System.Text.StringBuilder();
        sb.Append("<div class='col-sm-12'>");
        sb.Append("    <div class='form-group'>");
        sb.Append($"        <label>Mandatory Subject</label> {mandatory}<br />");
        sb.Append($"        <b style='font-size:12px;'>{label}</b><br />");

        foreach (var opt in options)
        {
            sb.Append($"        <input type='checkbox' value='{opt.OptionValue}' name='chbox[]' id='chk_{opt.OptionValue}' onchange='selectTwo({opt.OptionValue})'> {opt.OptionText}<br />");
        }

        sb.Append("    </div>");
        sb.Append("</div>");
        sb.Append(@"
            <script>	
                function selectTwo(id){
                    var numberOfChecked = $('input[name=""chbox[]""]:checked').length;
                    if(numberOfChecked > 1){
                        $(""#chk_""+id).prop('checked',false);
                        swal({
                            title: 'Subject Limit Over',
                            html: '',
                            type: 'error',
                            showConfirmButton: true,
                            showCancelButton: false,
                            confirmButtonText:  'OK',
                            cancelButtonText:  '',
                            animation:  true,
                            allowEscapeKey:  false,
                            confirmButtonColor: '#f27474',
                            cancelButtonColor: '#f27474',
                            timer:  0,
                            allowOutsideClick:  false
                        });
                    }
                }
            </script>	
        ");

        return Content(sb.ToString(), "text/html");
    }

    [HttpGet]
    public IActionResult GetOccuDetFat(int f_occu_det)
    {
        if (f_occu_det == 1) // BUSINESS
        {
            return Content(@"
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Name of Firm <span>*</span></label>
                        <input type='text' class='form-control' name='f_buss_firm' id='f_buss_firm' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Type of Business <span>*</span></label>
                        <input type='text' class='form-control' name='f_buss_type' id='f_buss_type' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>If Shop Keeper, Name of Shop <span>*</span></label>
                        <input type='text' class='form-control' name='f_buss_shopkeeper' id='f_buss_shopkeeper' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Nature of Ownership <span>*</span></label>
                        <input type='text' class='form-control' name='f_buss_ownership' id='f_buss_ownership' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Self Employed <span>*</span></label>
                        <input type='text' class='form-control' name='f_self_employed' id='f_self_employed' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
            ", "text/html");
        }
        else if (f_occu_det == 2) // SERVICE
        {
            return Content(@"
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Name of the Organisation <span>*</span></label>
                        <input type='text' class='form-control' name='f_service_org' id='f_service_org' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Designation <span>*</span></label>
                        <input type='text' class='form-control' name='f_service_degi' id='f_service_degi' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Office No./Mobile No. <span>*</span></label>
                        <input type='number' class='form-control' name='f_service_mob_no' id='f_service_mob_no' onkeypress='if(this.value.length==10) { return false;}' min='0' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Office Address <span>*</span></label>
                        <textarea class='form-control' name='f_service_add' id='f_service_add' rows='4' required></textarea>
                    </div>
                </div>
            ", "text/html");
        }
        else if (f_occu_det == 3) // PROFESSIONAL
        {
            return Content(@"
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Doctor/Engineer/Lawyer/Advocate(If other please specify below) <span>*</span></label>
                        <input type='text' class='form-control' name='f_service_degi' id='f_service_degi' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
            ", "text/html");
        }
        return Content("");
    }

    [HttpGet]
    public IActionResult GetOccuDetMot(int m_occu_det)
    {
        if (m_occu_det == 1) // BUSINESS
        {
            return Content(@"
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Name of Firm <span>*</span></label>
                        <input type='text' class='form-control' name='m_buss_firm' id='m_buss_firm' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Type of Business <span>*</span></label>
                        <input type='text' class='form-control' name='m_buss_type' id='m_buss_type' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>If Shop Keeper, Name of Shop <span>*</span></label>
                        <input type='text' class='form-control' name='m_buss_shopkeeper' id='m_buss_shopkeeper' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Nature of Ownership <span>*</span></label>
                        <input type='text' class='form-control' name='m_buss_ownership' id='m_buss_ownership' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Self Employed <span>*</span></label>
                        <input type='text' class='form-control' name='m_self_employed' id='m_self_employed' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
            ", "text/html");
        }
        else if (m_occu_det == 2) // SERVICE
        {
            return Content(@"
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Name of the Organisation <span>*</span></label>
                        <input type='text' class='form-control' name='m_service_org' id='m_service_org' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Designation <span>*</span></label>
                        <input type='text' class='form-control' name='m_service_degi' id='m_service_degi' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Office No./Mobile No. <span>*</span></label>
                        <input type='number' class='form-control' name='m_service_mob_no' id='m_service_mob_no' onkeypress='if(this.value.length==10) { return false;}' min='0' required>
                    </div>
                </div>
                
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Office Address <span>*</span></label>
                        <textarea class='form-control' name='m_service_add' id='m_service_add' rows='4' required></textarea>
                    </div>
                </div>
            ", "text/html");
        }
        else if (m_occu_det == 3) // PROFESSIONAL
        {
            return Content(@"
                <div class='col-sm-12'>
                    <div class='form-group'>
                        <label>Doctor/Engineer/Lawyer/Advocate(If other please specify below) <span>*</span></label>
                        <input type='text' class='form-control' name='m_service_degi' id='m_service_degi' pattern='^[a-zA-Z][\sa-zA-Z]*' onkeypress='return event.charCode >= 65 && event.charCode <= 90 || event.charCode >= 97 && event.charCode <= 122 || event.charCode == 32 || event.charCode == 46' required>
                    </div>
                </div>
            ", "text/html");
        }
        return Content("");
    }

    private void GetSubjectMappings(string streamVal, string checkedVal, out string s1, out string s2, out string s3, out string s4, out string s5, out string s6)
    {
        s1 = "English";
        s2 = "—";
        s3 = "—";
        s4 = "—";
        s5 = "—";
        s6 = "—";

        var opt = _context.StreamSubjectOptions.FirstOrDefault(o => o.StreamValue == streamVal && o.OptionValue == checkedVal);
        if (opt != null)
        {
            s1 = !string.IsNullOrEmpty(opt.Sub1) ? opt.Sub1 : "—";
            s2 = !string.IsNullOrEmpty(opt.Sub2) ? opt.Sub2 : "—";
            s3 = !string.IsNullOrEmpty(opt.Sub3) ? opt.Sub3 : "—";
            s4 = !string.IsNullOrEmpty(opt.Sub4) ? opt.Sub4 : "—";
            s5 = !string.IsNullOrEmpty(opt.Sub5) ? opt.Sub5 : "—";
            s6 = !string.IsNullOrEmpty(opt.Sub6) ? opt.Sub6 : "—";
        }
    }

    [HttpPost]
    public IActionResult ToggleRegistration(string status)
    {
        if (Request.Cookies["AdminSession"] != "Authenticated")
        {
            return Json(new { success = false, message = "Unauthorized" });
        }

        if (status != "Open" && status != "Closed")
        {
            return Json(new { success = false, message = "Invalid status" });
        }

        var setting = _context.PortalSettings.FirstOrDefault(s => s.SettingKey == "RegistrationStatus");
        if (setting == null)
        {
            setting = new PortalSetting { SettingKey = "RegistrationStatus", SettingValue = status };
            _context.PortalSettings.Add(setting);
        }
        else
        {
            setting.SettingValue = status;
        }
        _context.SaveChanges();

        return Json(new { success = true });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
