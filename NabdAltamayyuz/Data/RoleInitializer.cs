using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using NabdAltamayyuz.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace NabdAltamayyuz.Models
{
    public static class RoleInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. التأكد من إنشاء قاعدة البيانات
            await context.Database.EnsureCreatedAsync();

            // إذا كان النظام يحتوي على مستخدمين بالفعل، نتوقف لمنع التكرار
            if (await context.Users.AnyAsync())
            {
                return;
            }

            Console.WriteLine("--> بدء ضخ البيانات التجريبية الضخمة في النظام...");

            // ==========================================
            // 1. إنشاء حساب المالك (Super Admin)
            // ==========================================
            var superAdmin = new ApplicationUser
            {
                FullName = "المالك (Super Admin)",
                Email = "admin@nabd.com",
                PasswordHash = "admin123",
                Role = UserRole.SuperAdmin,
                JobTitle = "المدير العام",
                PhoneNumber = "0500000000",
                NationalId = "1000000000",
                CreatedAt = DateTime.Now,
                Status = "Active",
                IsSuspended = false
            };
            context.Users.Add(superAdmin);
            await context.SaveChangesAsync();

            // ==========================================
            // قوائم بيانات عشوائية لتوليد مئات السجلات
            // ==========================================
            int nationalIdCounter = 1010101010;
            int phoneCounter = 500000001;
            var random = new Random();

            string[] firstNames = { "أحمد", "محمد", "سارة", "فهد", "خالد", "نورة", "مريم", "عبدالله", "ياسر", "ريم", "عمر", "محمود", "ليلى", "هند", "ماجد", "سعد", "تركي", "نواف", "فيصل", "عبير" };
            string[] lastNames = { "العتيبي", "القحطاني", "الدوسري", "المطيري", "الغامدي", "الزهراني", "الشمري", "الشهري", "السبيعي", "الحربي", "اليامي", "العنزي", "المالكي", "عسيري" };
            string[] companyNames = { "نبض التميز", "الأفق لتقنية المعلومات", "الرواد للمقاولات", "الخبراء للاستشارات", "رؤية المستقبل", "قمة الإنجاز", "الدرع الواقي", "مسارات التطور", "الحلول الذكية", "الريادة المتقدمة" };
            string[] jobTitles = { "مطور برمجيات", "أخصائي موارد بشرية", "محاسب", "مدير تسويق", "خدمة عملاء", "مصمم جرافيك", "مهندس مدني", "سکرتير تنفيذي", "محلل بيانات", "مندوب مبيعات" };
            string[] tasksTitles = { "مراجعة تقرير المبيعات", "تحديث بيانات العملاء", "تصميم إعلان السوشيال ميديا", "الاجتماع الأسبوعي للفريق", "برمجة الواجهة الجديدة", "تدقيق الفواتير", "زيارة موقع العميل", "كتابة محتوى المدونة", "جرد المخزون", "تحليل أداء المنافسين" };

            // ==========================================
            // 2. حلقة ضخ البيانات الضخمة (شركات، موظفين، حضور، مهام)
            // ==========================================
            for (int c = 0; c < companyNames.Length; c++)
            {
                // أ. إضافة الشركة
                var company = CreateCompany(companyNames[c] + " (فرع " + (c + 1) + ")", (c + 1).ToString(), "41732" + c, "05" + random.Next(10000000, 99999999), $"info{c}@company.com");
                context.Companies.Add(company);
                await context.SaveChangesAsync(); // نحفظ لنحصل على أرقام (IDs)

                // ب. إضافة مدير للشركة
                var companyAdmin = CreateUser($"مدير {company.Name}", $"admin{c}@company.com", UserRole.CompanyAdmin, "مدير عام", (nationalIdCounter++).ToString(), $"0{phoneCounter++}", company.Id);
                context.Users.Add(companyAdmin);

                // ج. إضافة مشرفين اثنين (HR) لكل شركة
                for (int s = 1; s <= 2; s++)
                {
                    var subAdmin = CreateUser($"مشرف {s} - {company.Name}", $"hr{c}_{s}@company.com", UserRole.SubAdmin, "مشرف موارد بشرية", (nationalIdCounter++).ToString(), $"0{phoneCounter++}", company.Id);
                    context.Users.Add(subAdmin);
                }

                // د. إضافة 10 إلى 15 موظف لكل شركة (المجموع سيكون حوالي 120-150 موظف)
                int employeesCount = random.Next(10, 16);
                for (int i = 0; i < employeesCount; i++)
                {
                    string randomName = firstNames[random.Next(firstNames.Length)] + " " + lastNames[random.Next(lastNames.Length)];
                    string randomJob = jobTitles[random.Next(jobTitles.Length)];

                    var employee = CreateUser(randomName, $"emp{c}_{i}@company.com", UserRole.Employee, randomJob, (nationalIdCounter++).ToString(), $"0{phoneCounter++}", company.Id);
                    context.Users.Add(employee);
                    await context.SaveChangesAsync(); // حفظ للحصول على Employee Id

                    // هـ. إضافة سجلات حضور لكل موظف لآخر 20 يوم (المجموع سيكون حوالي 2000 إلى 3000 سجل)
                    for (int daysAgo = 1; daysAgo <= 20; daysAgo++)
                    {
                        var targetDate = DateTime.Today.AddDays(-daysAgo);

                        // تجاهل يوم الجمعة والسبت
                        if (targetDate.DayOfWeek == DayOfWeek.Friday || targetDate.DayOfWeek == DayOfWeek.Saturday)
                            continue;

                        var timeIn = targetDate.AddHours(8).AddMinutes(random.Next(-15, 15));
                        var timeOut = targetDate.AddHours(16).AddMinutes(random.Next(0, 30));

                        var attendance = new Attendance
                        {
                            EmployeeId = employee.Id,
                            Date = targetDate,
                            DayName = targetDate.ToString("dddd", new CultureInfo("ar-SA")),
                            TimeIn = timeIn,
                            TimeOut = timeOut,
                            IsManualEntry = false,
                            Notes = random.Next(1, 10) > 9 ? "تسجيل متأخر بسبب زحام" : ""
                        };
                        context.Attendances.Add(attendance);
                    }

                    // و. إضافة 10 مهام لكل موظف (المجموع سيكون حوالي 1200 إلى 1500 مهمة)
                    for (int t = 0; t < 10; t++)
                    {
                        var isCompleted = random.Next(0, 2) == 1; // 50% منجزة
                        var taskDate = DateTime.Today.AddDays(-random.Next(1, 15));

                        var task = new WorkTask
                        {
                            Title = tasksTitles[random.Next(tasksTitles.Length)] + " (مهمة " + t + ")",
                            Description = "تفاصيل هذه المهمة مسندة عشوائياً للموظف كجزء من محاكاة النظام الضخمة. يُرجى مراجعة المرفقات عند الإنجاز.",
                            AssignedToId = employee.Id,
                            CreatedById = companyAdmin.Id,
                            StartDate = taskDate,
                            DueDate = taskDate.AddDays(random.Next(1, 5)),
                            IsCompleted = isCompleted,
                            // تم إصلاح الخطأ هنا باستخدام الـ Enum الصحيح الخاص بنظامك
                            Status = isCompleted ? NabdAltamayyuz.Models.TaskStatus.Completed : NabdAltamayyuz.Models.TaskStatus.Pending,
                            StatusReason = isCompleted ? "تم التسليم بنجاح" : "يتم العمل عليها حالياً"
                        };
                        context.WorkTasks.Add(task);
                    }
                }

                // حفظ دفعة الشركة الحالية بالكامل في قاعدة البيانات
                try
                {
                    await context.SaveChangesAsync();
                    Console.WriteLine($"تم ضخ بيانات الشركة: {company.Name} بنجاح.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Seed Error] Could not save changes for company {c}: {ex.Message}");
                }
            }

            Console.WriteLine("--> تم الانتهاء من ضخ آلاف السجلات بنجاح! النظام الآن ممتلئ.");
        }

        // ==========================================
        // دوال مساعدة (Helpers) لتسريع وتسهيل الكود
        // ==========================================
        private static Company CreateCompany(string name, string officeId, string sequenceNumber, string phone, string email)
        {
            return new Company
            {
                Name = name,
                UnifiedNumber = "700" + new Random().Next(1000000, 9999999).ToString(),
                RegistrationNumber = "1010" + new Random().Next(100000, 999999).ToString(),
                TaxNumber = "300" + new Random().Next(100000000, 999999999).ToString() + "00003",
                Email = email,
                PhoneNumber = phone,
                ResponsiblePerson = "المدير العام",
                NationalAddressShortCode = "RRRD2929",
                EstLaborOfficeId = officeId,
                EstSequenceNumber = sequenceNumber,
                SubscriptionStartDate = DateTime.Now.AddDays(-new Random().Next(1, 60)),
                SubscriptionEndDate = DateTime.Now.AddDays(new Random().Next(100, 300)),
                PaymentTerm = PaymentTerm.Annual,
                NotificationDaysBeforeExpiry = 30,
                AllowedEmployees = 100,
                AllowedSubAccounts = 5,
                PricePerEmployee = 100,
                TaxRate = 15,
                CreatedAt = DateTime.Now,
                IsSuspended = false
            };
        }

        private static ApplicationUser CreateUser(string fullName, string email, UserRole role, string jobTitle, string nationalId, string phone, int companyId)
        {
            return new ApplicationUser
            {
                FullName = fullName,
                Email = email,
                PasswordHash = "123456",
                Role = role,
                JobTitle = jobTitle,
                PhoneNumber = phone,
                NationalId = nationalId,
                CompanyId = companyId,
                CreatedAt = DateTime.Now,
                Status = "Active",
                IsSuspended = false
            };
        }
    }
}