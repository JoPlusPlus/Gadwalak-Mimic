# GadwalakMimic

Exam lookup for the Fall 2026 final exams of the Faculty of Computer and Information Sciences, Ain Shams University. A student enters their student number and sees their assigned exams with the date, time, duration, and location.

**Live app:** [Gadwalak-mimic](https://gadwalak-mimic-alpha.vercel.app/)

## Background

The timetables and attendance lists were published as PDFs. They were messy to read and couldn't be loaded into a database, so I converted them to Excel first.

After conversion, the data was loaded into a database with EF Core, and each enrollment was matched to its exam time. Finally, the data was exported to JSON files that a static search page reads directly.

Current data:

- 4,455 students
- 53 courses
- 24,384 enrollments

## Features

- Student search by student number, showing the student's name, ID, level, and department.
- Exam times imported from the schedule spreadsheet and matched to each enrollment by course code and department.
- One JSON file per student, so the page downloads only the file for the number that was searched.
- Export of all students, or of a single student by passing the student number as an argument.

## How It Works

1. The search page checks that the input contains only letters and digits.
2. It fetches `data/<studentNumber>.json`. A 404 response shows "No student found with that number."
3. The page renders the student's profile and one card per exam, sorted by time.

## Data Pipeline

1. **Convert the PDFs to Excel.** The attendance lists and the timetable were converted to `.xlsx` files, since the PDFs were messy to read.
2. **Seed students, courses, and enrollments.** The first seed function inserts students and courses, then creates the enrollments using the IDs returned by those inserts.
3. **Normalize course codes.** The same course is written in different formats in the source files, such as `CIS160` and `CIS 160`. Every code is cleaned with:
   ```csharp
   Regex.Replace(row.Cell(1).GetString(), @"[^a-zA-Z0-9]", "")
   ```
   This removes spaces and other symbols, so both formats become `CIS160`.
4. **Match exam times.** The same course can have different exam times for different departments, so each enrollment is matched by course code and the student's department. `SeedExamTime` then sets `ScheduledAt` and `Duration` on the enrollment.
   - A row that lists several departments, such as `CS, IS, SC, CSys`, is split into one entry per department.
5. **Handle second attempts.** Some students take an exam again with another department's group. If a course doesn't have an exam for the student's own department, the lookup falls back to an exam for that course in any department. This case is handled, so those enrollments still receive a time.
6. **Export.** The export writes one JSON file per student to `wwwroot/data`.

## Performance: Bulk Database Writes

The data has thousands of rows (24,384 enrollments alone), so writes go through **EFCore.BulkExtensions** to stay fast:

- **`BulkInsertAsync`** inserts many rows at once during seeding.
- **`BulkUpdateAsync`** saves the exam time (`ScheduledAt`) and `Duration` on the enrollments in one operation.

Measured timings:

| Operation | Rows | Time |
|---|---|---|
| Insert enrollments | 24,384 | 671 ms |
| Update enrollments | 24,384 | 979 ms |

Both send rows in batches instead of one statement per row or a tracked `SaveChanges` over thousands of entities.

## Technologies Used

- **C# and .NET 10** (`net10.0`, with nullable reference types and implicit usings enabled).
- **SQL Server** as the database.
- **Entity Framework Core 10** (`Microsoft.EntityFrameworkCore.SqlServer`) for the database context, migrations, and queries. `Microsoft.EntityFrameworkCore.Design` and `Microsoft.EntityFrameworkCore.Tools` support the `dotnet ef` commands.
- **EFCore.BulkExtensions.SqlServer** for fast bulk writes: `BulkInsertAsync` to insert rows while seeding, and `BulkUpdateAsync` to save the updated enrollments in one operation.
- **ClosedXML** to read the Excel files.
- **Microsoft.Extensions.Configuration.Json** to read `appsettings.json`.
- **Microsoft.Extensions.Hosting** for the generic host.
- **System.Text.Json** to write the student files.
- **HTML, CSS, and vanilla JavaScript** for the search page, with no framework or build step.
- **Python `http.server`** to preview `wwwroot` locally.
- **Vercel** to host the static files.

## Project Structure

```
GadwalakMimic/
├── Program.cs            Runs the seed functions and the JSON export
├── Data/                 EF Core DbContext
├── Entities/             Student, Course, ExamEnrollment
├── Dtos/                 ExamEnrollmentDto, the flat row used by the export
├── Migrations/           EF Core migrations for the database schema
├── excel/
│   └── Final_Exams_Fall_2026.xlsx   Timetable used by SeedExamTime
└── wwwroot/              Static frontend, published as-is
    ├── index.html        Search page
    ├── style.css         Responsive styles
    └── data/             One <studentNumber>.json per student (generated)
```

- `Entities/` holds the tables. `ExamEnrollment` has a nullable `ScheduledAt` and a `Duration`, which the exam time import fills in.
- `Dtos/` keeps the export's row shape separate from the entities, so the export reads only the fields it needs.
- `wwwroot/` is the only part that gets published. `index.html` fetches `data/<studentNumber>.json` with a relative path, so the page and the `data` folder must be served from the same root.

## Run Locally

**You need:** the .NET 10 SDK, SQL Server, and Python (only to preview the page).

1. Set your SQL Server connection string in `appsettings.json`.
2. Make sure the Excel files are in the `excel/` folder.
3. From the project folder (where the `.csproj` is), run:

   ```bash
   dotnet restore                        # installs all packages from the .csproj
   dotnet tool install --global dotnet-ef   # once, if you don't have it
   dotnet ef database update             # creates the database
   dotnet run                            # seeds the data and exports the JSON files
   ```

4. Preview the search page:

   ```bash
   cd wwwroot
   python -m http.server 8000
   ```

   Then open <http://localhost:8000>.
