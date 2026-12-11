using HncContacts.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<ContactPhone> ContactPhones => Set<ContactPhone>();
    public DbSet<ContactEmail> ContactEmails => Set<ContactEmail>();
    public DbSet<ContactPhoto> ContactPhotos => Set<ContactPhoto>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Contact>(entity =>
        {
            entity.ToTable("Contacts", table =>
            {
                table.HasCheckConstraint(
                    "CK_Contacts_Dni",
                    "length(\"Dni\") = 8 AND \"Dni\" NOT GLOB '*[^0-9]*'");
                table.HasCheckConstraint(
                    "CK_Contacts_Category",
                    "\"Category\" IN (1, 2, 3)");
            });

            entity.Property(contact => contact.Dni)
                .HasMaxLength(8)
                .IsRequired();
            entity.HasIndex(contact => contact.Dni)
                .IsUnique();
            entity.Property(contact => contact.FirstNames)
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(contact => contact.LastNames)
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(contact => contact.Category)
                .HasConversion<int>()
                .IsRequired();
        });

        modelBuilder.Entity<ContactPhone>(entity =>
        {
            entity.Property(phone => phone.Number)
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(phone => phone.NormalizedNumber)
                .HasMaxLength(16)
                .IsRequired();
            entity.HasIndex(phone => new { phone.ContactId, phone.NormalizedNumber })
                .IsUnique();
            entity.HasIndex(phone => phone.NormalizedNumber);
            entity.HasOne(phone => phone.Contact)
                .WithMany(contact => contact.Phones)
                .HasForeignKey(phone => phone.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ContactEmail>(entity =>
        {
            entity.Property(email => email.Address)
                .HasMaxLength(254)
                .IsRequired();
            entity.Property(email => email.NormalizedAddress)
                .HasMaxLength(254)
                .IsRequired();
            entity.HasIndex(email => new { email.ContactId, email.NormalizedAddress })
                .IsUnique();
            entity.HasIndex(email => email.NormalizedAddress);
            entity.HasOne(email => email.Contact)
                .WithMany(contact => contact.Emails)
                .HasForeignKey(email => email.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ContactPhoto>(entity =>
        {
            entity.HasKey(photo => photo.ContactId);
            entity.Property(photo => photo.ContentType)
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(photo => photo.Content)
                .IsRequired();
            entity.HasOne(photo => photo.Contact)
                .WithOne(contact => contact.Photo)
                .HasForeignKey<ContactPhoto>(photo => photo.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.Property(auditEvent => auditEvent.Action)
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(auditEvent => auditEvent.ActorUserId)
                .IsRequired();
            entity.HasIndex(auditEvent => auditEvent.OccurredAtUtc);
            entity.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(auditEvent => auditEvent.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
