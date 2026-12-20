using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

// Q01-- Method Syntax
var today = new DateTime(2026, 3, 15);
var thirtyDaysAgo = today.AddDays(-30);

var inactiveStudents = db.StudentList
    .Where(student =>
        student.AdmissionDate.Year == 2025 &&
        (student.User.LastLoginAtUtc == null ||
         student.User.LastLoginAtUtc <= thirtyDaysAgo))
    .OrderBy(student => student.User.LastLoginAtUtc)
    .Take(9)

    .Select(student => new
     {
         StudentNumber = student.StudentNumber,
         Name = student.User.FirstName + " " + student.User.LastName,
         LastLogin = student.User.LastLoginAtUtc
     });

Console.WriteLine("Q01 - Method Syntax");

foreach (var student in inactiveStudents)
{
    Console.WriteLine(
        $"{student.StudentNumber}   {student.Name}   last login: {student.LastLogin?.ToString("yyyy-MM-dd") ?? "never"}");
}

// Q01 - Query Syntax
var inactiveStudentsQuery =
    (from student in db.StudentList
     where student.AdmissionDate.Year == 2025 &&
           (student.User.LastLoginAtUtc == null ||
            student.User.LastLoginAtUtc <= thirtyDaysAgo)
     orderby student.User.LastLoginAtUtc
     select new
     {
         StudentNumber = student.StudentNumber,
         Name = student.User.FirstName + " " + student.User.LastName,
         LastLogin = student.User.LastLoginAtUtc
     })
    .Take(9);

Console.WriteLine("Q01 - Query Syntax");

foreach (var student in inactiveStudentsQuery)
{
    Console.WriteLine(
        $"{student.StudentNumber}   {student.Name}   last login: {student.LastLogin?.ToString("yyyy-MM-dd") ?? "never"}");
}


// Q02-- Method Syntax

// 1. Get CS101 course
var course = db.CourseList
    .First(course => course.Code == "CS101");

// 2. Get the first module
var firstModule = db.CourseModuleList
    .Where(module => module.CourseId == course.Id)
    .OrderBy(module => module.SortOrder) // (SortOrder) Sort lessons in display order
    .First();

// 3. Get lessons in order
var lessons = firstModule.Lessons
    .OrderBy(lesson => lesson.SortOrder);

Console.WriteLine("Q02 - Method Syntax");

int number = 1;

foreach (var lesson in lessons)
{
    Console.WriteLine(
        $"{number}. CS101 {lesson.Title} ({lesson.EstimatedMinutes ?? 0} min)");

    number++;
}

// 4. Calculate total minutes
var totalMinutes = firstModule.Lessons
    .Sum(lesson => lesson.EstimatedMinutes ?? 0);

Console.WriteLine($"Total: {totalMinutes} min");


// Query Syntax

var firstModuleQuery =
    (from module in db.CourseModuleList
     where module.CourseId == course.Id
     orderby module.SortOrder
     select module).First();

var lessonsQuery =
    from lesson in firstModuleQuery.Lessons
    orderby lesson.SortOrder
    select lesson;

Console.WriteLine("\nQ02 - Query Syntax");

number = 1;

foreach (var lesson in lessonsQuery)
{
    Console.WriteLine(
        $"{number}. CS101 {lesson.Title} ({lesson.EstimatedMinutes ?? 0} min)");

    number++;
}

var totalMinutesQuery = firstModuleQuery.Lessons
    .Sum(lesson => lesson.EstimatedMinutes ?? 0);

Console.WriteLine($"Total: {totalMinutesQuery} min");



// Q03

var emptySections = db.SectionList
    .Where(section =>
        section.Term.TermCode == "2026-SPRING" &&
        section.Enrollments.Count == 0);

Console.WriteLine("\nQ03 ------------");

foreach (var section in emptySections)
{
    Console.WriteLine(
        $"{section.SectionCode} - {section.Course.Code} {section.Course.Title} - Capacity: {section.Capacity}");
}



// Q04

var instructors = db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Take(5);

Console.WriteLine("\nQ04 ------------");

foreach (var instructor in instructors)
{
    Console.WriteLine(
        $"{instructor.HireDate} - {instructor.User.FirstName} {instructor.User.LastName} - {instructor.AcademicTitle}");
}


// Q05

var schedule = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Student.StudentNumber == "S202500108" &&
        enrollment.Section.Term.TermCode == "2026-SPRING" &&
        enrollment.EnrollmentStatus.Code == "ENROLLED")
    .SelectMany(enrollment => enrollment.Section.MeetingSlots)
    .OrderBy(slot => "SMTWRF".IndexOf(slot.DayCode))
    .ThenBy(slot => slot.StartTime);

Console.WriteLine("\nQ05 ------------");

foreach (var slot in schedule)
{
    Console.WriteLine(
        $"{slot.DayCode} {slot.StartTime:HH:mm}-{slot.EndTime:HH:mm} " +
        $"{slot.Section.Course.Code} {slot.Section.Course.Title} " +
        $"@ {slot.Section.Location}");
}



// Q06

var today2 = new DateTime(2026, 3, 15);

var sections = db.SectionInstructorList
    .Where(item =>
        item.Instructor.EmployeeNumber == "EMP-2015-1000" &&
        item.Section.Term.TermCode == "2026-SPRING")
    .Select(item => item.Section)
    .Select(section => new
    {
        section.SectionCode,
        section.Capacity,

        Enrolled = section.Enrollments.Count(enrollment =>
            enrollment.EnrollmentStatus.Code == "ENROLLED"),

        Waitlist = section.Enrollments.Count(enrollment =>
            enrollment.WaitlistPosition != null)
    })
    .OrderByDescending(section =>
        section.Capacity == 0 ? 0 :
        (double)section.Enrolled / section.Capacity);

Console.WriteLine("\nQ06 ------------");

foreach (var section in sections)
{
    var percentage = section.Capacity == 0
        ? 0
        : section.Enrolled * 100.0 / section.Capacity;

    Console.WriteLine(
        $"{section.SectionCode} {section.Enrolled}/{section.Capacity} " +
        $"({percentage:F0}%) waitlist {section.Waitlist}");
}


// Q07

var paymentSummary = db.PaymentMethodList
    .Select(method => new
    {
        Name = method.Name,

        Total = method.Payments
            .Where(payment => payment.PaidAtUtc != null)
            .Sum(payment => payment.Amount),

        Largest = method.Payments
            .Where(payment => payment.PaidAtUtc != null)
            .Select(payment => payment.Amount)
            .DefaultIfEmpty(0)
            .Max()
    })
    .OrderByDescending(method => method.Total);

Console.WriteLine("\nQ07 ------------");

foreach (var method in paymentSummary)
{
    Console.WriteLine(
        $"{method.Name} - Total: {method.Total:N0} EGP, Largest: {method.Largest:N0} EGP");
}



// Q08

var instructorsOff = db.InstructorList
    .Where(instructor =>
        instructor.SectionAssignments.Count(assignment =>
            assignment.Section.Term.TermCode == "2026-SPRING") == 0);

Console.WriteLine("\nQ08 ------------");

foreach (var instructor in instructorsOff)
{
    Console.WriteLine(
        $"{instructor.Department.Code} {instructor.User.FirstName} {instructor.User.LastName} ({instructor.AcademicTitle})");
}




// Q09

var courseResults = db.CourseList
    .Where(course =>
        course.Code.Contains("data", StringComparison.OrdinalIgnoreCase) ||
        course.Title.Contains("data", StringComparison.OrdinalIgnoreCase))
    .Select(course => new
    {
        Type = "Course",
        Code = course.Code,
        Name = course.Title
    });

var programResults = db.ProgramList
    .Where(program =>
        program.Code.Contains("data", StringComparison.OrdinalIgnoreCase) ||
        program.Name.Contains("data", StringComparison.OrdinalIgnoreCase))
    .Select(program => new
    {
        Type = "Program",
        Code = program.Code,
        Name = program.Name
    });

var departmentResults = db.DepartmentList
    .Where(department =>
        department.Code.Contains("data", StringComparison.OrdinalIgnoreCase) ||
        department.Name.Contains("data", StringComparison.OrdinalIgnoreCase))
    .Select(department => new
    {
        Type = "Department",
        Code = department.Code,
        Name = department.Name
    });

// Combine all search results
var allResults = courseResults
    .Concat(programResults)
    .Concat(departmentResults);

Console.WriteLine("\nQ09 ------------");
Console.WriteLine($"{allResults.Count()} results; Courses tab:");

foreach (var item in courseResults)
{
    Console.WriteLine($"{item.Code} {item.Name}");
}



// Q10
var sectionsFill = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .Select(section => new
    {
        Section = section,

        EnrolledCount = section.Enrollments.Count(enrollment =>
            enrollment.EnrollmentStatus.CountsTowardCapacity),

        NextStudent = section.Enrollments
            .Where(enrollment => enrollment.WaitlistPosition != null)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .FirstOrDefault()
    })
    .Where(item =>
        item.EnrolledCount < item.Section.Capacity &&
        item.NextStudent != null)
    .Take(5);

Console.WriteLine( "\nQ10 ------------");
foreach (var item in sectionsFill)
{
    Console.WriteLine(
        $"{item.Section.SectionCode} promote " +
        $"{item.NextStudent!.Student.StudentNumber} " +
        $"(waitlist #{item.NextStudent.WaitlistPosition})");
}


// Q11
var roster = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.SectionCode == "CS101-T6-S1" &&
        enrollment.EnrollmentStatus.Code == "ENROLLED")
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .Skip(10)
    .Take(10)
    .Select(enrollment => new
    {
        FirstName = enrollment.Student.User.FirstName,
        LastName = enrollment.Student.User.LastName
    });
Console.WriteLine(  "Q11 ------------");
foreach (var student in roster)
{
    Console.WriteLine($"{student.LastName}, {student.FirstName}");
}


// Q12
var invoice = db.InvoiceList
    .First(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014");

var items = db.InvoiceItemList
    .Where(item => item.InvoiceId == invoice.Id);

Console.WriteLine("Q12 ------------");
foreach (var item in items)
{
    Console.WriteLine($"{item.Description} - {item.LineAmount}");
}

var total = items.Sum(item => item.LineAmount);

var paid = db.PaymentList
    .Where(payment =>
        payment.InvoiceId == invoice.Id &&
        payment.PaidAtUtc != null)
    .Sum(payment => payment.Amount);

var remaining = total - paid;

Console.WriteLine($"Total: {total}");
Console.WriteLine($"Paid: {paid}");
Console.WriteLine($"Remaining: {remaining}");


// Q13
var unpaidStudentEmails = db.InvoiceList
    .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
    .Select(invoice => invoice.Student.User.Email)
    .Distinct()
    .OrderBy(email => email)
    .ToList();
Console.WriteLine(  "Q13 ------------");
for (int i = 0; i < unpaidStudentEmails.Count; i += 100)
{
    var batch = unpaidStudentEmails
        .Skip(i)
        .Take(100)
        .ToList();

    Console.WriteLine(
        $"batch of {batch.Count}: {batch.First()} .. {batch.Last()}");
}


// Q14
var studentNo = db.StudentList
    .First(student => student.StudentNumber == "S202400059");

var membership = studentNo.Memberships
    .First(membership => membership.IsActive && !membership.IsDeleted);

var programCourses = db.ProgramCourseList
    .Where(programCourse => programCourse.ProgramId == membership.ProgramId);

var passedCourses = db.EnrollmentList
    .Where(enrollment =>
        enrollment.StudentId == studentNo.Id &&
        enrollment.FinalScore >= 60);

var availableCourses = programCourses
    .Where(programCourse =>
        !passedCourses.Any(enrollment =>
            enrollment.Section.CourseId == programCourse.CourseId))
    .Where(programCourse =>
        db.CoursePrerequisiteList
            .Where(prerequisite => prerequisite.CourseId == programCourse.CourseId)
            .All(prerequisite =>
                passedCourses.Any(enrollment =>
                    enrollment.Section.CourseId == prerequisite.PrerequisiteCourseId &&
                    enrollment.FinalScore >= prerequisite.MinimumGradePercent)))
    .Select(programCourse => programCourse.Course.Code)
    .OrderBy(courseCode => courseCode);

Console.WriteLine("Q14 ------------");
Console.WriteLine($"{membership.Program.Code}, passed {passedCourses.Select(enrollment => enrollment.Section.CourseId).Distinct().Count()} courses");

foreach (var courseCode in availableCourses)
{
    Console.WriteLine(courseCode);
}

// Q15
var probationStudents = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Student.CurrentGpa < 2.0m &&
        enrollment.Section.Term.TermCode == "2026-SPRING" &&
        enrollment.EnrollmentStatus.Code == "ENROLLED" &&
        enrollment.AttendanceRecords.Any(record =>
            !record.AttendanceStatus.CountsAsPresent))
    .OrderBy(enrollment => enrollment.Student.CurrentGpa)
    .ThenBy(enrollment => enrollment.Student.StudentNumber)
    .Take(10);
Console.WriteLine("Q15 ------------");
foreach (var enrollment in probationStudents)
{
    Console.WriteLine(
        $"{enrollment.Student.StudentNumber} " +
        $"{enrollment.Student.CurrentGpa:F2} " +
        $"{enrollment.Section.Course.Code}");
}


// Q16
var perfectAttendance = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2025-SPRING" &&
        enrollment.EnrollmentStatus.AllowsAttendance)
    .Select(enrollment => new
    {
        StudentNumber = enrollment.Student.StudentNumber,
        CourseCode = enrollment.Section.Course.Code,

        SessionsCount = db.AttendanceSessionList.Count(session =>
            session.SectionId == enrollment.SectionId),

        HasPerfectAttendance = db.AttendanceSessionList
            .Where(session => session.SectionId == enrollment.SectionId)
            .All(session =>
                db.AttendanceRecordList.Any(record =>
                    record.EnrollmentId == enrollment.Id &&
                    record.AttendanceSessionId == session.Id &&
                    record.AttendanceStatus.CountsAsPresent &&
                    record.MinutesLate == 0))
    })
    .Where(item =>
        item.SessionsCount > 0 &&
        item.HasPerfectAttendance)
    .OrderBy(item => item.StudentNumber)
    .ThenBy(item => item.CourseCode)
    .Take(8);
Console.WriteLine("Q16 ------------");
foreach (var item in perfectAttendance)
{
    Console.WriteLine(
        $"{item.StudentNumber} {item.CourseCode} ({item.SessionsCount} sessions)");
}

// Q17
var atRiskStudents = db.StudentList
    .Where(student =>
        student.CurrentGpa < 2.0m &&
        student.Enrollments.Any(enrollment =>
            enrollment.Section.Term.TermCode == "2026-SPRING" &&
            enrollment.EnrollmentStatus.Code == "ENROLLED"))
    .Select(student => new
    {
        StudentNumber = student.StudentNumber,
        GPA = student.CurrentGpa,

        Debt = student.Invoices
            .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
            .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
    })
    .Where(student => student.Debt > 0)
    .OrderBy(student => student.GPA)
    .ThenByDescending(student => student.Debt)
    .Take(8);
Console.WriteLine("Q17 ------------");
foreach (var student in atRiskStudents)
{
    Console.WriteLine(
        $"{student.StudentNumber}     GPA {student.GPA:F2}     owes {student.Debt}");
}

// Q18
var hardestCourses = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2025-SPRING" &&
        enrollment.FinalScore != null)
    .GroupBy(enrollment => enrollment.Section.Course.Code)
    .Select(course1 => new
    {
        CourseCode = course1.Key,
        Average = course1.Average(enrollment => enrollment.FinalScore!.Value),
        Minimum = course1.Min(enrollment => enrollment.FinalScore!.Value),
        Maximum = course1.Max(enrollment => enrollment.FinalScore!.Value)
    })
    .OrderBy(course => course.Average)
    .Take(5);
Console.WriteLine("Q18 ------------");
foreach (var item in hardestCourses)
{
    Console.WriteLine(
        $"{item.CourseCode} avg {item.Average:F2} " +
        $"min {item.Minimum:F2} max {item.Maximum:F2}");
}


// Q19
var student2 = db.StudentList
    .First(student => student.StudentNumber == "S202300178");

var transcript = student2.Enrollments
    .Where(enrollment => enrollment.FinalGrade != null)
    .OrderBy(enrollment => enrollment.Section.Term.StartDate)
    .ThenBy(enrollment => enrollment.Section.Course.Code);
Console.WriteLine("Q19 ------------");
foreach (var enrollment in transcript)
{
    Console.WriteLine(
        $"{enrollment.Section.Term.TermCode}       " +
        $"{enrollment.Section.Course.Code}    " +
        $"{enrollment.FinalGrade}    " +
        $"{enrollment.Section.Course.CreditHours}h");
}

var earnedCredits = transcript
    .Where(enrollment =>
        enrollment.FinalScore.HasValue &&
        enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
    .Sum(enrollment => enrollment.Section.Course.CreditHours);

var lastTerm = student2.Enrollments
    .OrderByDescending(enrollment => enrollment.Section.Term.StartDate)
    .Select(enrollment => enrollment.Section.Term.TermCode)
    .FirstOrDefault();

Console.WriteLine($"Credits earned: {earnedCredits}h");
Console.WriteLine($"Last term studied: {lastTerm ?? "None"}");


// Q20
var coursesNeedingSections = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course)
    .Where(course =>
        course.All(section =>
            section.Capacity > 0 &&
            section.Enrollments.Count(enrollment =>
                enrollment.EnrollmentStatus.CountsTowardCapacity) * 100
                >= section.Capacity * 80)
        &&
        course.Any(section =>
            section.Enrollments.Any(enrollment =>
                enrollment.WaitlistPosition != null)))
    .Select(course => new
    {
        CourseCode = course.Key.Code,
        SectionsCount = course.Count()
    });
Console.WriteLine("Q20 ------------");
foreach (var item in coursesNeedingSections)
{
    Console.WriteLine(
        $"{item.CourseCode}: {item.SectionsCount} sections");
}