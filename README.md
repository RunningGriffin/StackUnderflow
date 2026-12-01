# StackUnderflow

ClassMate is a student planner for managing courses and assignments.

## Database Setup - Gabriel

ClassMate uses Neon PostgreSQL. The application stores courses, assignments,
notes, study logs, study sessions, and user settings.

### Run ClassMate locally

1. In the Neon Console, open your development database branch. Click **Connect**,
   select **.NET**, and copy the connection string.
2. From the root of the `StackUnderflow` repository, save the connection string
   with .NET user secrets. Paste the string when PowerShell prompts you.

   ```powershell
   $connection = Read-Host "Paste your Neon .NET connection string"
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connection --project .\src\ClassMate\ClassMate.csproj
   ```

   Store connection strings in user secrets to keep database credentials out of Git.

3. Start the application.

   ```powershell
   dotnet run --project .\src\ClassMate\ClassMate.csproj --launch-profile http
   ```

4. Open [ClassMate](http://localhost:5184). If your development database is new,
   register a test account and add a course before creating an assignment.

ClassMate applies pending database migrations automatically at startup. To apply
them manually, install `dotnet-ef` if you need it, then run the database update
from the repository root.

```powershell
dotnet tool install --global dotnet-ef --version 10.0.13
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project .\src\ClassMate\ClassMate.csproj
```

## Features

Sign in to manage your courses and assignments.

### Course Management

**Course Management:** Allows user to add, view, edit, delete, and archive their courses.

All course management features require the student to be logged in.

**Features:**
- Add a course with a name, course code, instructor, color, semester, and year.
- View active and archived courses.
- Edit or delete an active course.
- Archive a course to move it out of the active list while keeping its information.
-Restore course to add back into active courses

**How to Use:**
1.To add a course, open **Courses**, select **+**, enter the course information, and save.
2. Use the edit, delete, or archive/restore buttons to manage created course.

**Validation:**
-Course Name: required
-User Logged In: required


### Note Management

**Note Management:** Allows user to add, view, edit, and delete their notes. It allows user to filter notes by course and be able to access notes in the course page. 

All course management features require the student to be logged in.

**Features:**
-Add Note: Add note title, content, and select related course.
-View Notes: View notes already added. Expand note to see notes longer than 100 characters. Notes are available to view when in course tab.
-Filter Notes: Filter notes by course.
-Edit Notes: Be able to edit any note. User can change any of the features (ex:title, content, course)
-Delete Notes: Delete any note that is created. 

**How to Use:** 
1.Navigate to Notes page.
2.Select the option to add new note (circle with "+")
3.Enter note information and push save.
4.View the course below.
5.Use the available edit, or delete buttons to manage created notes.

**Validation:**
-Note Title: Required
-Note Course Selection: Required
-Note Management: Checks to see if user is logged in.

### Assignment Management

Students can create, view, edit, and delete assignments for their own courses.
Each saved assignment shows its title, course, due date, and priority badge.

1. Open Assignments from the sidebar.
2. Select a course, enter a title, and choose a due date. If you choose
   a date before today for a new assignment, a warning appears below the date.
   You can still save the assignment, and it will appear as Overdue.
   Choose Low, Medium, or High priority. The default is Medium.
3. Click Save Assignment. To update it later, click Edit, then
   Save Changes. Use Cancel to discard the edit.
4. Select Due date or Priority under Sort assignments by. Priority
   sorts High, then Medium, then Low. Assignments with the same
   priority appear in due-date order.
5. Use Mark complete or Mark incomplete to save a status change.
   Incomplete assignments due before today are highlighted and labeled
   Overdue. Completing one clears the highlight and label. Marking it
   incomplete restores them if the assignment is still overdue.
6. To remove an assignment, click Delete, then Confirm delete.

The course, title, and due date are required. A blank or whitespace-only title
prevents the assignment from being saved. Students can select only their own
courses and manage only their own assignments.

### Study Sessions

Students can schedule study sessions for their own courses so they can plan
their study time.

1. Open **Study Sessions** from the sidebar. You need at least one course first.
2. Choose a course, a date, a start time, and a duration in minutes
   (5 to 720). The form suggests the next full hour and 60 minutes.
3. Click **Schedule Session**. Sessions can't be scheduled in the past: past
   days are greyed out in the date picker, and a start time that has already
   passed shows an error and won't save.
4. To change a session, click **Edit**, then **Save Changes**. Use **Cancel** to
   discard the edit. A session that already happened can still be edited
   (for example, its duration), but its start can't be moved into the past.
5. To remove a session, click **Delete**, then **Confirm delete**.

Upcoming sessions are listed soonest first, with an **In progress** badge while
a session is running. Finished sessions move to **Past Sessions**.

"Now" is worked out in the student's own time zone (reported by the browser),
not the server's, since Azure runs in UTC. `StudySession.StartTime` stores the
local start time the student entered, which the calendar and reminders can use
as is.

### Weekly Study Goals

Students can set a weekly study-hours goal and log the hours they study.

1. Open **Study Goals** from the sidebar.
2. Under **Weekly Goal**, enter how many hours you want to study each week
   (0.5 to 168) and click **Set Goal**. Change it any time with **Update Goal**.
3. Under **Log Study Hours**, choose the date you studied and the number of
   hours (0.25 to 24), then click **Log Hours**. Future dates can't be logged,
   and one day can't add up to more than 24 hours.
4. The progress bar under **This Week** shows hours logged compared with your
   goal for the current week (Monday to Sunday). It turns green when you reach
   the goal.
5. Progress starts over each Monday, because only the current week's entries
   count. Last week's total is shown under the bar.
6. To remove a mistake, click **Delete** next to an entry under
   **This Week's Entries**, then **Confirm delete**.

### Weekly and Monthly Calendar

Students can see their assignment deadlines and study sessions in one calendar so they can plan their week or month

1. Open Calendar from the sidebar and choose Week or Month
2. Use Previous and Next to move between weeks or months. Select Today to return to the current week or month
3. Click assignment or study session to expand its details. Each item displays its course name and color

The calendar only shows their own items. When you add, edit, or delete an assignment or study session, the calendar reflects that change

### Assignment and Study Session Reminders

Students can choose how far in advance they see reminders so they can prepare for deadlines and study sessions

1. Open Settings and choose 1 hour, 3 hours, 1day, or 2 days before the event. The default is 1 day
2. Click Save settings, then Home. The Upcoming reminders section shows the assignments and study sessions within that time window

Study session reminders use the scheduled start time. For reminders, an assignment is due at 11:59 p.m. on its due date in local time.
Rescheduling an item updates its reminder. Marking as assignment complete removes it from upcoming reminders.

### Theme Selector

**Theme Selector:** allows the logged in user to choose which theme they would like to use, whether dark or light, and saves that preference.

**Features:**
-Button for light theme
-Button for dark theme
-Defaults to light if none is chosen

**How to Use:**
1. Login as user.
2. Go to settings tab in the menu.
3. Go to the appearance section.
4. Choose theme (light/dark)
5. Saves automatically

**Validation:**
-User Logged In: Required


### Navigation and Branding


### Student Dashboard

An easy eay for student to manage their assignments, weekly goals and courses.

## Deployment

ClassMate uses Azure App Service for hosting and Neon PostgreSQL for its
database. Pushes to `main` trigger the GitHub Actions workflow at
`.github/workflows/deploy-azure.yml`.

For one-time Azure setup, run `az login` and `gh auth login`, then run
`bash scripts/azure-setup.sh` from the repository root.
