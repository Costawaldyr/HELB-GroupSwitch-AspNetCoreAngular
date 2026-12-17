using GroupSwitch.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Activity = GroupSwitch.Data.Entities.Activity;

namespace GroupSwitch.Data
{
    public class GroupSwitchDbContext : DbContext
    {

        private const string CapacityCheckName = "CK_StudentGroups_Capacity_Positive";
        private const string CapacityCheckSql = "[Capacity] IS NULL OR [Capacity] > 0";


        public GroupSwitchDbContext(DbContextOptions<GroupSwitchDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students => Set<Student>();
        public DbSet<StudyBlock> StudyBlocks => Set<StudyBlock>();
        public DbSet<StudentGroup> StudentGroups => Set<StudentGroup>();
        public DbSet<Assignment> Assignments => Set<Assignment>();
        public DbSet<VirtualCategory> VirtualCategories => Set<VirtualCategory>();
        public DbSet<ChangeRequest> ChangeRequests => Set<ChangeRequest>();


        public DbSet<Activity> Activities => Set<Activity>();
        public DbSet<ScheduledSession> ScheduledSessions => Set<ScheduledSession>();
        public DbSet<ScheduleCoverage> ScheduleCoverages => Set<ScheduleCoverage>();
        public DbSet<ImportRun> ImportRuns => Set<ImportRun>();
        public DbSet<ImportLogEntry> ImportLogEntries => Set<ImportLogEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            ConfigureStudents(modelBuilder);
            ConfigureStudentGroups(modelBuilder);
            ConfigureAssignments(modelBuilder);
            ConfigureChangeRequests(modelBuilder);
        }

        private static void ConfigureStudents(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Student>()
                .HasOne(student => student.User)
                .WithOne()
                .HasForeignKey<Student>(student => student.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Student>()
                .HasMany(student => student.VirtualCategories)
                .WithMany(category => category.Students);
        }

        private static void ConfigureStudentGroups(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentGroup>()
                .HasOne(group => group.StudyBlock)
                .WithMany(block => block.Groups)
                .HasForeignKey(group => group.StudyBlockId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StudentGroup>()
                .HasIndex(group => new { group.StudyBlockId, group.Name })
                .IsUnique();

            modelBuilder.Entity<StudentGroup>()
                .ToTable(table => table.HasCheckConstraint(CapacityCheckName, CapacityCheckSql));
        }

        private static void ConfigureAssignments(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Assignment>()
                .HasOne(assignment => assignment.Student)
                .WithMany(student => student.Assignments)
                .HasForeignKey(assignment => assignment.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Assignment>()
                .HasOne(assignment => assignment.StudentGroup)
                .WithMany(group => group.Assignments)
                .HasForeignKey(assignment => assignment.StudentGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Assignment>()
                .HasOne(assignment => assignment.StudyBlock)
                .WithMany()
                .HasForeignKey(assignment => assignment.StudyBlockId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private static void ConfigureChangeRequests(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChangeRequest>()
                .HasOne(request => request.Student)
                .WithMany(student => student.ChangeRequests)
                .HasForeignKey(request => request.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChangeRequest>()
                .HasOne(request => request.Assignment)
                .WithMany()
                .HasForeignKey(request => request.AssignmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChangeRequest>()
                .HasOne(request => request.FromGroup)
                .WithMany()
                .HasForeignKey(request => request.FromGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChangeRequest>()
                .HasOne(request => request.ToGroup)
                .WithMany()
                .HasForeignKey(request => request.ToGroupId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
