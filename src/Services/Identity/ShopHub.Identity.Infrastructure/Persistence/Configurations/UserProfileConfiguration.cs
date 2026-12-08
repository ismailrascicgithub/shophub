using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopHub.Identity.Domain.Entities;

namespace ShopHub.Identity.Infrastructure.Persistence.Configurations;

public sealed class UserProfileConfiguration
    : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(
        EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("UserProfiles");

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.Id)
            .ValueGeneratedNever();

        builder.Property(profile => profile.KeycloakUserId)
            .HasMaxLength(255)
            .IsRequired();

        builder.HasIndex(profile => profile.KeycloakUserId)
            .IsUnique();

        builder.Property(profile => profile.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(profile => profile.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(profile => profile.Email)
            .HasMaxLength(320)
            .IsRequired();

        builder.Property(profile => profile.PhoneNumber)
            .HasMaxLength(30);

        builder.Property(profile => profile.CreatedAt)
            .IsRequired();

        builder.Property(profile => profile.UpdatedAt)
            .IsRequired();

        builder.Property(
        profile => profile.LastIdentityTokenIssuedAt)
        .IsRequired()
        .IsConcurrencyToken();
    }
}