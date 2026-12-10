-- Batch 1
USE [aspnet-UniversityManagementSystem-94df72f7-7fbd-479a-b528-a6293ddb1f9f];
GO

-- Batch 2
CREATE PROCEDURE GetAllCourses
    @ProfessorUserId nvarchar(450)
AS
BEGIN
    SELECT c.Id, c.Title,
           (SELECT COUNT(*) FROM Enrollments e WHERE e.CourseId = c.Id) AS EnrollmentCount,
           (SELECT COUNT(*) FROM Assignments a WHERE a.CourseId = c.Id) AS AssignmentCount
    FROM Courses c
    INNER JOIN Professors p ON c.ProfessorId = p.Id
    INNER JOIN AspNetUsers u ON p.UserId = u.Id
    WHERE u.Id = @ProfessorUserId
END
GO

-- Batch 3
CREATE PROCEDURE UpdateOrDeleteCourse
    @CourseId INT,
    @NewTitle NVARCHAR(100) = NULL,
    @Action NVARCHAR(10) = 'UPDATE'
AS
BEGIN
    SET NOCOUNT ON;

    IF @Action = 'UPDATE'
    BEGIN
        UPDATE Courses
        SET Title = @NewTitle
        WHERE Id = @CourseId;
    END
    ELSE IF @Action = 'DELETE'
    BEGIN
        DELETE FROM Courses
        WHERE Id = @CourseId;
    END
END;
GO

EXEC UpdateOrDeleteCourse @CourseId = 1, @NewTitle = 'Advanced Math', @Action = 'UPDATE';
