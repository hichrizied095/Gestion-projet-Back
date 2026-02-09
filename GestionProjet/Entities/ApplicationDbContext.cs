using Microsoft.EntityFrameworkCore;
using System;
using GestionProjet.Entities;

namespace GestionProjet.Entities
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<BoardColumn> Columns { get; set; }
        public DbSet<TaskItem> Tasks { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Attachment> Attachments { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<Meeting> Meetings { get; set; }
        public DbSet<MeetingAttendee> MeetingAttendees { get; set; }
        public DbSet<MeetingDecision> MeetingDecisions { get; set; }
        public DbSet<GestionProjet.Entities.Message> Message { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unique username
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();
            modelBuilder.Entity<User>()
               .HasIndex(u => u.Email)
               .IsUnique()
               .HasFilter("[Email] IS NOT NULL");

            // One-to-many: User → Projects
            modelBuilder.Entity<Project>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.Projects)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);

            // One-to-many: Project → Columns
            modelBuilder.Entity<BoardColumn>()
                .HasOne(c => c.Project)
                .WithMany(p => p.Columns)
                .HasForeignKey(c => c.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // One-to-many: Column → Tasks
            modelBuilder.Entity<TaskItem>()
                .HasOne(t => t.Column)
                .WithMany(c => c.Tasks)
                .HasForeignKey(t => t.ColumnId)
                .OnDelete(DeleteBehavior.Cascade);

            // One-to-many: Task → Comments
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.TaskItem)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TaskItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // One-to-many: User → Comments
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction); // Pour éviter le conflit de cascade

            // Notification → User (1-N) → Cascade OK (si user supprimé → notif supprimée)
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Notification → Project (optionnel) → pas de cascade pour éviter cycle
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Project)
                .WithMany(p => p.Notifications)
                .HasForeignKey(n => n.ProjectId)
                .OnDelete(DeleteBehavior.NoAction);

            // Notification → TaskItem (optionnel) → pas de cascade pour éviter cycle
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.TaskItem)
                .WithMany(t => t.Notifications)
                .HasForeignKey(n => n.TaskItemId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany()
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);
            // Meeting -> Project  (NO CASCADE)
            modelBuilder.Entity<Meeting>()
              .HasOne(m => m.Project)
              .WithMany(p => p.Meetings)
              .HasForeignKey(m => m.ProjectId)
              .OnDelete(DeleteBehavior.Cascade);

            // MeetingAttendee -> Meeting (CASCADE DELETE)
            modelBuilder.Entity<MeetingAttendee>()
                .HasOne(ma => ma.Meeting)
                .WithMany(m => m.Attendees)
                .HasForeignKey(ma => ma.MeetingId)
                .OnDelete(DeleteBehavior.Cascade);

            // MeetingAttendee -> User (NO ACTION)
            modelBuilder.Entity<MeetingAttendee>()
                .HasOne(ma => ma.User)
                .WithMany()
                .HasForeignKey(ma => ma.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // MeetingDecision -> Meeting (CASCADE DELETE)
            modelBuilder.Entity<MeetingDecision>()
                .HasOne(md => md.Meeting)
                .WithMany(m => m.Decisions)
                .HasForeignKey(md => md.MeetingId)
                .OnDelete(DeleteBehavior.Cascade);

            // MeetingDecision -> TaskItem (NO ACTION)
            modelBuilder.Entity<MeetingDecision>()
                .HasOne(md => md.TaskItem)
                .WithMany()
                .HasForeignKey(md => md.TaskItemId)
                .OnDelete(DeleteBehavior.NoAction);

        }
    }
}