using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class ItemCategoryConfiguration : IEntityTypeConfiguration<ItemCategory>
{
    public void Configure(EntityTypeBuilder<ItemCategory> builder)
    {
        builder.ToTable("ItemCategories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Name).HasMaxLength(80).IsRequired();
        builder.Property(category => category.Description).HasMaxLength(300).IsRequired();
        builder.HasIndex(category => category.Name).IsUnique();

        builder.HasData(
            Category("04cfabed-3357-4edf-9d2c-863f8b725201", "Tools & DIY", "Hand tools, power tools, and project equipment."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725202", "Home & Garden", "Household goods, kitchen items, and gardening supplies."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725203", "Electronics", "Devices, small appliances, and accessories."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725204", "Sports & Outdoors", "Sports gear, camping equipment, and outdoor items."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725205", "Books & Learning", "Books, school supplies, and learning materials."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725206", "Clothing & Accessories", "Clothing, shoes, and accessories."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725207", "Kids & Baby", "Children's toys, games, and baby items."),
            Category("04cfabed-3357-4edf-9d2c-863f8b725208", "Other", "Items outside the other categories."));
    }

    private static ItemCategory Category(string id, string name, string description) => new()
    {
        Id = Guid.Parse(id),
        Name = name,
        Description = description,
        IsActive = true
    };
}
