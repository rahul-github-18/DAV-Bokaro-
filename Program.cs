using Microsoft.EntityFrameworkCore;
using Dav4BokaroDotNet.Data;
using Dav4BokaroDotNet.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

var app = builder.Build();

// Auto-create database and tables on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    
    // Apply ALTER TABLE schema updates for existing database installations
    try { db.Database.ExecuteSqlRaw("ALTER TABLE `Registrations` ADD COLUMN `IsPaid` TINYINT NOT NULL DEFAULT 0;"); } catch {}
    try { db.Database.ExecuteSqlRaw("ALTER TABLE `Registrations` ADD COLUMN `PaymentTxnId` LONGTEXT NULL;"); } catch {}
    try { db.Database.ExecuteSqlRaw("ALTER TABLE `Registrations` ADD COLUMN `PaymentDate` DATETIME(6) NULL;"); } catch {}
    try { db.Database.ExecuteSqlRaw("ALTER TABLE `Registrations` ADD COLUMN `PaymentAmount` DOUBLE NOT NULL DEFAULT 0;"); } catch {}

    db.Database.ExecuteSqlRaw(@"
        CREATE TABLE IF NOT EXISTS `Registrations` (
            `Id` INT NOT NULL AUTO_INCREMENT,
            `reg_class` LONGTEXT NOT NULL,
            `email` LONGTEXT NOT NULL,
            `contact_no` LONGTEXT NOT NULL,
            `first_nm` LONGTEXT NOT NULL,
            `middle_nm` LONGTEXT NULL,
            `last_nm` LONGTEXT NULL,
            `dob` DATETIME(6) NOT NULL,
            `dob_no` LONGTEXT NULL,
            `stu_age_no` LONGTEXT NULL,
            `gender` LONGTEXT NOT NULL,
            `blood_grp` LONGTEXT NOT NULL,
            `religion` LONGTEXT NOT NULL,
            `stu_caste` LONGTEXT NOT NULL,
            `category` LONGTEXT NOT NULL,
            `nationality` LONGTEXT NOT NULL,
            `mother_tounge` LONGTEXT NOT NULL,
            `stu_aadhaar_no` LONGTEXT NULL,
            `stu_spcial_need` LONGTEXT NOT NULL,
            `special_need_write` LONGTEXT NULL,
            `add_proff_doc` LONGTEXT NOT NULL,
            `doc_det_write` LONGTEXT NULL,
            `r_house_no` LONGTEXT NOT NULL,
            `r_road_street` LONGTEXT NOT NULL,
            `r_locality` LONGTEXT NOT NULL,
            `r_ps_po` LONGTEXT NOT NULL,
            `r_district` LONGTEXT NOT NULL,
            `r_pin_code` LONGTEXT NOT NULL,
            `r_state` LONGTEXT NOT NULL,
            `r_country` LONGTEXT NOT NULL,
            `p_house_no` LONGTEXT NULL,
            `p_road_street` LONGTEXT NULL,
            `p_locality` LONGTEXT NULL,
            `p_ps_po` LONGTEXT NULL,
            `p_district` LONGTEXT NULL,
            `p_pin_code` LONGTEXT NULL,
            `p_state` LONGTEXT NULL,
            `p_country` LONGTEXT NULL,
            `last_attended_sch` LONGTEXT NOT NULL,
            `board` LONGTEXT NOT NULL,
            `med_of_ins` LONGTEXT NOT NULL,
            `class_xi_percent` DOUBLE NOT NULL,
            `class_x_percent` DOUBLE NOT NULL,
            `stream` LONGTEXT NOT NULL,
            `sub1` LONGTEXT NOT NULL,
            `sub2` LONGTEXT NOT NULL,
            `sub3` LONGTEXT NOT NULL,
            `sub4` LONGTEXT NOT NULL,
            `sub5` LONGTEXT NOT NULL,
            `sub6` LONGTEXT NOT NULL,
            `f_pre_nm` LONGTEXT NOT NULL,
            `f_nm` LONGTEXT NOT NULL,
            `f_aadhaar_no` LONGTEXT NULL,
            `f_edu_quali` LONGTEXT NULL,
            `f_income` LONGTEXT NOT NULL,
            `f_occupation` LONGTEXT NOT NULL,
            `f_alumni` LONGTEXT NOT NULL,
            `f_alumni_write` LONGTEXT NULL,
            `f_buss_firm` LONGTEXT NULL,
            `f_buss_type` LONGTEXT NULL,
            `f_buss_shopkeeper` LONGTEXT NULL,
            `f_buss_ownership` LONGTEXT NULL,
            `f_self_employed` LONGTEXT NULL,
            `f_service_org` LONGTEXT NULL,
            `f_service_degi` LONGTEXT NULL,
            `f_service_mob_no` LONGTEXT NULL,
            `f_service_add` LONGTEXT NULL,
            `m_pre_nm` LONGTEXT NOT NULL,
            `m_nm` LONGTEXT NOT NULL,
            `m_aadhaar_no` LONGTEXT NULL,
            `m_edu_quali` LONGTEXT NULL,
            `m_income` LONGTEXT NULL,
            `m_occupation` LONGTEXT NOT NULL,
            `m_alumni` LONGTEXT NOT NULL,
            `m_alumni_write` LONGTEXT NULL,
            `m_buss_firm` LONGTEXT NULL,
            `m_buss_type` LONGTEXT NULL,
            `m_buss_shopkeeper` LONGTEXT NULL,
            `m_buss_ownership` LONGTEXT NULL,
            `m_self_employed` LONGTEXT NULL,
            `m_service_org` LONGTEXT NULL,
            `m_service_degi` LONGTEXT NULL,
            `m_service_mob_no` LONGTEXT NULL,
            `m_service_add` LONGTEXT NULL,
            `no_boy` LONGTEXT NULL,
            `no_girl` LONGTEXT NULL,
            `tot_child` LONGTEXT NULL,
            `sibling_curr_studying` LONGTEXT NOT NULL,
            `first_sibling_name` LONGTEXT NULL,
            `first_sibling_class` LONGTEXT NULL,
            `first_sibling_adm_no` LONGTEXT NULL,
            `second_sibling_name` LONGTEXT NULL,
            `second_sibling_class` LONGTEXT NULL,
            `second_sibling_adm_no` LONGTEXT NULL,
            `is_transport` LONGTEXT NOT NULL,
            `bus_distance_write` LONGTEXT NULL,
            `emp_no` LONGTEXT NULL,
            `proficiency` LONGTEXT NOT NULL,
            `profincy_write` LONGTEXT NULL,
            `academic_performance` LONGTEXT NOT NULL,
            `exemplary_textbox` LONGTEXT NULL,
            `stu_photo` LONGBLOB NULL,
            `fat_photo` LONGBLOB NULL,
            `mot_photo` LONGBLOB NULL,
            `IsPaid` TINYINT NOT NULL DEFAULT 0,
            `PaymentTxnId` LONGTEXT NULL,
            `PaymentDate` DATETIME(6) NULL,
            `PaymentAmount` DOUBLE NOT NULL DEFAULT 0,
            `CreatedAt` DATETIME(6) NOT NULL,
            CONSTRAINT `PK_Registrations` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
    ");

    db.Database.ExecuteSqlRaw(@"
        CREATE TABLE IF NOT EXISTS `DropdownOptions` (
            `Id` INT NOT NULL AUTO_INCREMENT,
            `DropdownKey` LONGTEXT NOT NULL,
            `Value` LONGTEXT NOT NULL,
            `Text` LONGTEXT NOT NULL,
            `DisplayOrder` INT NOT NULL,
            CONSTRAINT `PK_DropdownOptions` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
    ");

    db.Database.ExecuteSqlRaw(@"
        CREATE TABLE IF NOT EXISTS `StreamSubjectOptions` (
            `Id` INT NOT NULL AUTO_INCREMENT,
            `StreamValue` LONGTEXT NOT NULL,
            `MandatorySubjects` LONGTEXT NOT NULL,
            `SubjectChoiceLabel` LONGTEXT NOT NULL,
            `OptionValue` LONGTEXT NOT NULL,
            `OptionText` LONGTEXT NOT NULL,
            `Sub1` LONGTEXT NOT NULL,
            `Sub2` LONGTEXT NOT NULL,
            `Sub3` LONGTEXT NOT NULL,
            `Sub4` LONGTEXT NOT NULL,
            `Sub5` LONGTEXT NOT NULL,
            `Sub6` LONGTEXT NOT NULL,
            CONSTRAINT `PK_StreamSubjectOptions` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
    ");

    db.Database.ExecuteSqlRaw(@"
        CREATE TABLE IF NOT EXISTS `SiblingDetails` (
            `Id` INT NOT NULL AUTO_INCREMENT,
            `RegistrationId` INT NOT NULL,
            `Name` LONGTEXT NOT NULL,
            `Class` LONGTEXT NOT NULL,
            `AdmissionNo` LONGTEXT NOT NULL,
            CONSTRAINT `PK_SiblingDetails` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
    ");

    db.Database.ExecuteSqlRaw(@"
        CREATE TABLE IF NOT EXISTS `PortalSettings` (
            `Id` INT NOT NULL AUTO_INCREMENT,
            `SettingKey` LONGTEXT NOT NULL,
            `SettingValue` LONGTEXT NOT NULL,
            CONSTRAINT `PK_PortalSettings` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
    ");

    db.Database.ExecuteSqlRaw(@"
        INSERT INTO `PortalSettings` (`SettingKey`, `SettingValue`)
        SELECT 'RegistrationStatus', 'Open'
        FROM DUAL
        WHERE NOT EXISTS (SELECT 1 FROM `PortalSettings` WHERE `SettingKey` = 'RegistrationStatus');
    ");

    if (!db.DropdownOptions.Any())
    {
        var options = new List<DropdownOption>
        {
            // reg_class
            new() { DropdownKey = "reg_class", Value = "XI", Text = "XI", DisplayOrder = 1 },
            
            // gender
            new() { DropdownKey = "gender", Value = "Male", Text = "MALE", DisplayOrder = 1 },
            new() { DropdownKey = "gender", Value = "Female", Text = "FEMALE", DisplayOrder = 2 },
            new() { DropdownKey = "gender", Value = "Trans", Text = "TRANSGENDER", DisplayOrder = 3 },
            
            // blood_grp
            new() { DropdownKey = "blood_grp", Value = "A+", Text = "A+", DisplayOrder = 1 },
            new() { DropdownKey = "blood_grp", Value = "A", Text = "A-", DisplayOrder = 2 },
            new() { DropdownKey = "blood_grp", Value = "B+", Text = "B+", DisplayOrder = 3 },
            new() { DropdownKey = "blood_grp", Value = "B", Text = "B-", DisplayOrder = 4 },
            new() { DropdownKey = "blood_grp", Value = "AB+", Text = "AB+", DisplayOrder = 5 },
            new() { DropdownKey = "blood_grp", Value = "AB", Text = "AB-", DisplayOrder = 6 },
            new() { DropdownKey = "blood_grp", Value = "O+", Text = "O+", DisplayOrder = 7 },
            new() { DropdownKey = "blood_grp", Value = "O", Text = "O-", DisplayOrder = 8 },
            
            // religion
            new() { DropdownKey = "religion", Value = "Buddhism", Text = "BUDDHISM", DisplayOrder = 1 },
            new() { DropdownKey = "religion", Value = "Christanity", Text = "CHRISTIANITY", DisplayOrder = 2 },
            new() { DropdownKey = "religion", Value = "Hinduism", Text = "HINDUISM", DisplayOrder = 3 },
            new() { DropdownKey = "religion", Value = "Islam", Text = "ISLAM", DisplayOrder = 4 },
            new() { DropdownKey = "religion", Value = "Jainism", Text = "JAINISM", DisplayOrder = 5 },
            new() { DropdownKey = "religion", Value = "Sarna", Text = "SARNA", DisplayOrder = 6 },
            new() { DropdownKey = "religion", Value = "Sikhism", Text = "SIKHISM", DisplayOrder = 7 },
            
            // stu_caste
            new() { DropdownKey = "stu_caste", Value = "General", Text = "GENERAL", DisplayOrder = 1 },
            new() { DropdownKey = "stu_caste", Value = "OBC", Text = "OBC", DisplayOrder = 2 },
            new() { DropdownKey = "stu_caste", Value = "St", Text = "ST", DisplayOrder = 3 },
            new() { DropdownKey = "stu_caste", Value = "Sc", Text = "SC", DisplayOrder = 4 },
            new() { DropdownKey = "stu_caste", Value = "Others", Text = "OTHERS", DisplayOrder = 5 },
            
            // category
            new() { DropdownKey = "category", Value = "others", Text = "OTHERS", DisplayOrder = 1 },
            
            // mother_tounge
            new() { DropdownKey = "mother_tounge", Value = "Hindi", Text = "HINDI", DisplayOrder = 1 },
            new() { DropdownKey = "mother_tounge", Value = "English", Text = "ENGLISH", DisplayOrder = 2 },
            new() { DropdownKey = "mother_tounge", Value = "Sanskrit", Text = "SANSKRIT", DisplayOrder = 3 },
            new() { DropdownKey = "mother_tounge", Value = "Urdu", Text = "URDU", DisplayOrder = 4 },
            new() { DropdownKey = "mother_tounge", Value = "Bengali", Text = "BENGALI", DisplayOrder = 5 },
            new() { DropdownKey = "mother_tounge", Value = "Odia", Text = "ODIA", DisplayOrder = 6 },
            new() { DropdownKey = "mother_tounge", Value = "Others", Text = "OTHERS", DisplayOrder = 7 },
            
            // stu_spcial_need
            new() { DropdownKey = "stu_spcial_need", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "stu_spcial_need", Value = "NO", Text = "NO", DisplayOrder = 2 },
            
            // add_proff_doc
            new() { DropdownKey = "add_proff_doc", Value = "1", Text = "AADHAAR CARD", DisplayOrder = 1 },
            new() { DropdownKey = "add_proff_doc", Value = "2", Text = "VOTER ID CARD", DisplayOrder = 2 },
            new() { DropdownKey = "add_proff_doc", Value = "3", Text = "POST PAID MOBILE BILL", DisplayOrder = 3 },
            new() { DropdownKey = "add_proff_doc", Value = "4", Text = "ELECTRICITY BILL", DisplayOrder = 4 },
            new() { DropdownKey = "add_proff_doc", Value = "5", Text = "PASSPORT", DisplayOrder = 5 },
            new() { DropdownKey = "add_proff_doc", Value = "6", Text = "GAS CONNECTION", DisplayOrder = 6 },
            new() { DropdownKey = "add_proff_doc", Value = "7", Text = "RATION CARD", DisplayOrder = 7 },
            
            // board
            new() { DropdownKey = "board", Value = "CBSE", Text = "CBSE", DisplayOrder = 1 },
            new() { DropdownKey = "board", Value = "ICSE", Text = "ICSE", DisplayOrder = 2 },
            new() { DropdownKey = "board", Value = "JAC", Text = "JAC", DisplayOrder = 3 },
            new() { DropdownKey = "board", Value = "Others", Text = "OTHERS", DisplayOrder = 4 },
            
            // med_of_ins
            new() { DropdownKey = "med_of_ins", Value = "English", Text = "ENGLISH", DisplayOrder = 1 },
            new() { DropdownKey = "med_of_ins", Value = "Hindi", Text = "HINDI", DisplayOrder = 2 },
            
            // stream
            new() { DropdownKey = "stream", Value = "1", Text = "PCM", DisplayOrder = 1 },
            new() { DropdownKey = "stream", Value = "2", Text = "PCB", DisplayOrder = 2 },
            new() { DropdownKey = "stream", Value = "3", Text = "COMMERCE", DisplayOrder = 3 },
            new() { DropdownKey = "stream", Value = "4", Text = "ARTS", DisplayOrder = 4 },
            
            // f_pre_nm
            new() { DropdownKey = "f_pre_nm", Value = "Mr", Text = "MR.", DisplayOrder = 1 },
            new() { DropdownKey = "f_pre_nm", Value = "Dr", Text = "DR.", DisplayOrder = 2 },
            new() { DropdownKey = "f_pre_nm", Value = "Late", Text = "LATE.", DisplayOrder = 3 },
            
            // m_pre_nm
            new() { DropdownKey = "m_pre_nm", Value = "Mrs", Text = "MRS.", DisplayOrder = 1 },
            new() { DropdownKey = "m_pre_nm", Value = "Ms", Text = "MS.", DisplayOrder = 2 },
            new() { DropdownKey = "m_pre_nm", Value = "Miss", Text = "MISS", DisplayOrder = 3 },
            new() { DropdownKey = "m_pre_nm", Value = "Dr", Text = "DR.", DisplayOrder = 4 },
            new() { DropdownKey = "m_pre_nm", Value = "Late", Text = "LATE", DisplayOrder = 5 },
            
            // f_occupation
            new() { DropdownKey = "f_occupation", Value = "1", Text = "BUSINESS", DisplayOrder = 1 },
            new() { DropdownKey = "f_occupation", Value = "2", Text = "SERVICE", DisplayOrder = 2 },
            new() { DropdownKey = "f_occupation", Value = "3", Text = "PROFESSIONAL", DisplayOrder = 3 },
            
            // m_occupation
            new() { DropdownKey = "m_occupation", Value = "1", Text = "BUSINESS", DisplayOrder = 1 },
            new() { DropdownKey = "m_occupation", Value = "2", Text = "SERVICE", DisplayOrder = 2 },
            new() { DropdownKey = "m_occupation", Value = "3", Text = "PROFESSIONAL", DisplayOrder = 3 },
            new() { DropdownKey = "m_occupation", Value = "4", Text = "HOME MAKER", DisplayOrder = 4 },
            
            // f_alumni
            new() { DropdownKey = "f_alumni", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "f_alumni", Value = "NO", Text = "NO", DisplayOrder = 2 },
            
            // m_alumni
            new() { DropdownKey = "m_alumni", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "m_alumni", Value = "NO", Text = "NO", DisplayOrder = 2 },
            
            // sibling_curr_studying
            new() { DropdownKey = "sibling_curr_studying", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "sibling_curr_studying", Value = "NO", Text = "NO", DisplayOrder = 2 },
            
            // is_transport
            new() { DropdownKey = "is_transport", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "is_transport", Value = "NO", Text = "NO", DisplayOrder = 2 },
            
            // proficiency
            new() { DropdownKey = "proficiency", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "proficiency", Value = "NO", Text = "NO", DisplayOrder = 2 },
            
            // academic_performance
            new() { DropdownKey = "academic_performance", Value = "YES", Text = "YES", DisplayOrder = 1 },
            new() { DropdownKey = "academic_performance", Value = "NO", Text = "NO", DisplayOrder = 2 }
        };
        db.DropdownOptions.AddRange(options);
        db.SaveChanges();
    }

    if (!db.StreamSubjectOptions.Any())
    {
        var list = new List<StreamSubjectOption>();

        // 1. PCM (Stream 1)
        var pcmOptions = new (string OptionText, string Sub5, string Sub6)[]
        {
            ("COMPUTER SCIENCE & PAINTING", "COMPUTER SCIENCE", "PAINTING"),
            ("I.P. & PAINTING", "I.P.", "PAINTING"),
            ("P.E. & PAINTING", "P.E.", "PAINTING"),
            ("P.E. & MUSIC", "P.E.", "MUSIC"),
            ("I.P. & P.E.", "I.P.", "P.E."),
            ("I.P. & MUSIC", "I.P.", "MUSIC"),
            ("COMPUTER SCIENCE & MUSIC", "COMPUTER SCIENCE", "MUSIC"),
            ("COMPUTER SCIENCE & P.E.", "COMPUTER SCIENCE", "P.E."),
            ("A.I. & MUSIC", "A.I.", "MUSIC"),
            ("A.I. & P.E.", "A.I.", "P.E."),
            ("A.I. & PAINTING", "A.I.", "PAINTING"),
            ("PAINTING & MUSIC", "PAINTING", "MUSIC")
        };
        for (int i = 0; i < pcmOptions.Length; i++)
        {
            list.Add(new StreamSubjectOption
            {
                StreamValue = "1",
                MandatorySubjects = "(English,Physics,Chemistry,Maths)",
                SubjectChoiceLabel = "Subject(5th Subject): <i style='color:red'>Select any one</i>",
                OptionValue = (i + 1).ToString(),
                OptionText = pcmOptions[i].OptionText,
                Sub1 = "English",
                Sub2 = "Physics",
                Sub3 = "Chemistry",
                Sub4 = "Maths",
                Sub5 = pcmOptions[i].Sub5,
                Sub6 = pcmOptions[i].Sub6
            });
        }

        // 2. PCB (Stream 2)
        var pcbOptions = new (string OptionText, string Sub5, string Sub6)[]
        {
            ("P.E. & PAINTING", "P.E.", "PAINTING"),
            ("MATHS & MUSIC", "MATHS", "MUSIC"),
            ("I.P. & PAINTING", "I.P.", "PAINTING"),
            ("I.P. & P.E.", "I.P.", "P.E."),
            ("I.P. & MUSIC", "I.P.", "MUSIC"),
            ("COMPUTER SCIENCE & PAINTING", "COMPUTER SCIENCE", "PAINTING"),
            ("COMPUTER SCIENCE & MUSIC", "COMPUTER SCIENCE", "MUSIC"),
            ("COMPUTER SCIENCE & P.E.", "COMPUTER SCIENCE", "P.E."),
            ("A.I. & PAINTING", "A.I.", "PAINTING"),
            ("A.I. & P.E.", "A.I.", "P.E."),
            ("A.I. & MUSIC", "A.I.", "MUSIC"),
            ("PAINTING & MUSIC", "PAINTING", "MUSIC"),
            ("P.E. & MUSIC", "P.E.", "MUSIC")
        };
        for (int i = 0; i < pcbOptions.Length; i++)
        {
            list.Add(new StreamSubjectOption
            {
                StreamValue = "2",
                MandatorySubjects = "(English,Physics,Chemistry,Biology)",
                SubjectChoiceLabel = "Subject(5th & 6th Subject): <i style='color:red'>Select any one</i>",
                OptionValue = (i + 1).ToString(),
                OptionText = pcbOptions[i].OptionText,
                Sub1 = "English",
                Sub2 = "Physics",
                Sub3 = "Chemistry",
                Sub4 = "Biology",
                Sub5 = pcbOptions[i].Sub5,
                Sub6 = pcbOptions[i].Sub6
            });
        }

        // 3. COMMERCE (Stream 3)
        var commerceOptions = new (string OptionText, string Sub5, string Sub6)[]
        {
            ("I.P. & APPLIED MATHS", "I.P.", "APPLIED MATHS"),
            ("I.P. & PAINTING", "I.P.", "PAINTING"),
            ("P.E. & PAINTING", "P.E.", "PAINTING"),
            ("P.E. & MUSIC", "P.E.", "MUSIC"),
            ("ENTREPRENEURSHIP & P.E.", "ENTREPRENEURSHIP", "P.E."),
            ("ENTREPRENEURSHIP & PAINTING", "ENTREPRENEURSHIP", "PAINTING"),
            ("ENTREPRENEURSHIP & MUSIC", "ENTREPRENEURSHIP", "MUSIC"),
            ("BANKING & P.E.", "BANKING", "P.E."),
            ("BANKING & PAINTING", "BANKING", "PAINTING"),
            ("BANKING & MUSIC", "BANKING", "MUSIC"),
            ("MATHS & P.E.", "MATHS", "P.E."),
            ("MATHS & PAINTING", "MATHS", "PAINTING"),
            ("MATHS & MUSIC", "MATHS", "MUSIC"),
            ("A.I. & P.E.", "A.I.", "P.E."),
            ("A.I. & PAINTING", "A.I.", "PAINTING"),
            ("A.I. & MUSIC", "A.I.", "MUSIC"),
            ("I.P. & P.E.", "I.P.", "P.E."),
            ("I.P. & MUSIC", "I.P.", "MUSIC")
        };
        for (int i = 0; i < commerceOptions.Length; i++)
        {
            list.Add(new StreamSubjectOption
            {
                StreamValue = "3",
                MandatorySubjects = "(English,Accounts,Business Studies,Economics)",
                SubjectChoiceLabel = "Subject(5th & 6th Subject): <i style='color:red'>Select any one</i>",
                OptionValue = (i + 1).ToString(),
                OptionText = commerceOptions[i].OptionText,
                Sub1 = "English",
                Sub2 = "Accounts",
                Sub3 = "Business Studies",
                Sub4 = "Economics",
                Sub5 = commerceOptions[i].Sub5,
                Sub6 = commerceOptions[i].Sub6
            });
        }

        // 4. ARTS (Stream 4)
        // Option 1: PAINTING
        list.Add(new StreamSubjectOption
        {
            StreamValue = "4",
            MandatorySubjects = "(English, Economics, Geography)",
            SubjectChoiceLabel = "Optional Subject(4th, 5th & 6th Subject): <i style='color:red'>Select any one</i>",
            OptionValue = "1",
            OptionText = "PAINTING",
            Sub1 = "English",
            Sub2 = "Economics",
            Sub3 = "Geography",
            Sub4 = "PAINTING",
            Sub5 = "—",
            Sub6 = "—"
        });

        var artsSub56Combinations = new (string Sub5, string Sub6)[]
        {
            ("ENTP", "P.E."),
            ("ENTP", "PAINTING"),
            ("ENTP", "MUSIC"),
            ("BANKING", "P.E."),
            ("BANKING", "PAINTING"),
            ("BANKING", "MUSIC"),
            ("MATHS", "P.E."),
            ("MATHS", "PAINTING"),
            ("MATHS", "MUSIC"),
            ("A.I.", "P.E."),
            ("A.I.", "PAINTING"),
            ("A.I.", "MUSIC"),
            ("I.P.", "P.E."),
            ("I.P.", "PAINTING"),
            ("I.P.", "MUSIC"),
            ("HINDI", "P.E."),
            ("HINDI", "PAINTING"),
            ("HINDI", "MUSIC")
        };

        // Options 2-19: HISTORY
        for (int i = 0; i < artsSub56Combinations.Length; i++)
        {
            var comb = artsSub56Combinations[i];
            list.Add(new StreamSubjectOption
            {
                StreamValue = "4",
                MandatorySubjects = "(English, Economics, Geography)",
                SubjectChoiceLabel = "Optional Subject(4th, 5th & 6th Subject): <i style='color:red'>Select any one</i>",
                OptionValue = (i + 2).ToString(),
                OptionText = $"HISTORY, {comb.Sub5} & {comb.Sub6}",
                Sub1 = "English",
                Sub2 = "Economics",
                Sub3 = "Geography",
                Sub4 = "HISTORY",
                Sub5 = comb.Sub5,
                Sub6 = comb.Sub6
            });
        }

        // Options 20-37: POL. SCIENCE
        for (int i = 0; i < artsSub56Combinations.Length; i++)
        {
            var comb = artsSub56Combinations[i];
            list.Add(new StreamSubjectOption
            {
                StreamValue = "4",
                MandatorySubjects = "(English, Economics, Geography)",
                SubjectChoiceLabel = "Optional Subject(4th, 5th & 6th Subject): <i style='color:red'>Select any one</i>",
                OptionValue = (i + 20).ToString(),
                OptionText = $"POL. SCIENCE, {comb.Sub5} & {comb.Sub6}",
                Sub1 = "English",
                Sub2 = "Economics",
                Sub3 = "Geography",
                Sub4 = "POL. SCIENCE",
                Sub5 = comb.Sub5,
                Sub6 = comb.Sub6
            });
        }

        db.StreamSubjectOptions.AddRange(list);
        db.SaveChanges();
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
