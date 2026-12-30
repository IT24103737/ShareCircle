using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IDataProtectionKeyContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<VerificationChallenge> VerificationChallenges
        => Set<VerificationChallenge>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

        public DbSet<OnboardingSession> OnboardingSessions
    => Set<OnboardingSession>();

    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<ItemCategory> ItemCategories => Set<ItemCategory>();

    public DbSet<ItemListing> ItemListings => Set<ItemListing>();

    public DbSet<WishlistEntry> WishlistEntries => Set<WishlistEntry>();

    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();

    public DbSet<BorrowRequest> BorrowRequests => Set<BorrowRequest>();
    public DbSet<DonationRequest> DonationRequests => Set<DonationRequest>();
    public DbSet<ExchangeRequest> ExchangeRequests => Set<ExchangeRequest>();
    public DbSet<MemberNotification> MemberNotifications => Set<MemberNotification>();
    public DbSet<MessageThread> MessageThreads => Set<MessageThread>();
    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();
    public DbSet<MemberReview> MemberReviews => Set<MemberReview>();
    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();
    public DbSet<CommunityItemRequest> CommunityItemRequests => Set<CommunityItemRequest>();
    public DbSet<CommunityOffer> CommunityOffers => Set<CommunityOffer>();

    public DbSet<BorrowingTransaction> BorrowingTransactions => Set<BorrowingTransaction>();

    // Call within a transaction to serialize session issuance with password changes.
    internal async Task<ApplicationUser?> LockUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var users = await Users
            .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Id" = {userId} FOR UPDATE""")
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return users.SingleOrDefault();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
