using System.Net;
using System.Buffers.Binary;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.DTOs.Borrowing;
using ShareCircle.Application.DTOs.Donations;
using ShareCircle.Application.DTOs.Exchanges;
using ShareCircle.Application.DTOs.Notifications;
using ShareCircle.Application.DTOs.Messages;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.DTOs.Community;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Domain.Constants;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.IntegrationTests.Fixtures;
using Xunit;

namespace ShareCircle.IntegrationTests.Controllers;

[Collection("Database Integration")]
public sealed class ItemCatalogApiTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private const string ListingsPath = "/api/listings";
    private const string TestPassword = "ListingTest@123";
    private readonly DatabaseFixture _database;
    private readonly ShareCircleApiFactory _factory;
    private readonly HttpClient _guest;
    private readonly List<Guid> _userIds = [];
    private readonly List<Guid> _categoryIds = [];

    public ItemCatalogApiTests(DatabaseFixture database)
    {
        _database = database;
        _factory = new ShareCircleApiFactory(database);
        _guest = CreateClient();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _guest.Dispose();
        await _factory.DisposeAsync();

        await using var context = _database.CreateContext();
        if (_userIds.Count > 0)
        {
            await context.CommunityOffers.Where(item => _userIds.Contains(item.OffererId) ||
                _userIds.Contains(item.Request.RequesterId)).ExecuteDeleteAsync();
            await context.CommunityItemRequests.Where(item => _userIds.Contains(item.RequesterId)).ExecuteDeleteAsync();
            await context.ModerationActions.Where(action => _userIds.Contains(action.ActorId)).ExecuteDeleteAsync();
            await context.MemberReviews.Where(item => _userIds.Contains(item.ReviewerId) ||
                _userIds.Contains(item.ReviewedUserId)).ExecuteDeleteAsync();
            await context.DirectMessages.Where(item => _userIds.Contains(item.SenderId) ||
                _userIds.Contains(item.Thread.OwnerId) || _userIds.Contains(item.Thread.ParticipantId)).ExecuteDeleteAsync();
            await context.MessageThreads.Where(item => _userIds.Contains(item.OwnerId) ||
                _userIds.Contains(item.ParticipantId)).ExecuteDeleteAsync();
            await context.MemberNotifications.Where(item => _userIds.Contains(item.RecipientId) ||
                _userIds.Contains(item.ActorId)).ExecuteDeleteAsync();
            await context.ExchangeRequests.Where(request => _userIds.Contains(request.RequesterId) ||
                _userIds.Contains(request.RequestedListing.OwnerId)).ExecuteDeleteAsync();
            await context.DonationRequests.Where(request => _userIds.Contains(request.RecipientId) ||
                _userIds.Contains(request.Listing.OwnerId)).ExecuteDeleteAsync();
            await context.BorrowRequests.Where(request => _userIds.Contains(request.BorrowerId) ||
                _userIds.Contains(request.Listing.OwnerId)).ExecuteDeleteAsync();
            await context.ItemListings.Where(listing => _userIds.Contains(listing.OwnerId)).ExecuteDeleteAsync();
            await context.Users.Where(user => _userIds.Contains(user.Id)).ExecuteDeleteAsync();
        }

        if (_categoryIds.Count > 0)
        {
            await context.ItemCategories.Where(category => _categoryIds.Contains(category.Id)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task CommunityRequests_PublicCanSearchButOnlyOwnerCanCloseAndReopen()
    {
        const string path = "/api/community-requests";
        var (requesterId, requesterClient) = await SignInAsync();
        var (_, otherClient) = await SignInAsync();
        var (_, outsiderClient) = await SignInAsync();
        using var requester = requesterClient;
        using var other = otherClient;
        using var outsider = outsiderClient;
        var categoryId = await CategoryAsync();
        var input = new CommunityRequestInput { CategoryId = categoryId, Title = "  Sewing machine  ",
            Description = "  Needed for a community project  ", City = "  Colombo  " };

        using var anonymousCreate = await _guest.PostAsJsonAsync(path, input);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousCreate.StatusCode);
        using var create = await requester.PostAsJsonAsync(path, input);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<CommunityRequestResponse>();
        Assert.NotNull(created);
        Assert.Equal(requesterId, created.RequesterId);
        Assert.Equal("Sewing machine", created.Title);
        Assert.Equal("Colombo", created.City);

        using var browse = await _guest.GetAsync($"{path}?search=sewing&categoryId={categoryId}&city=colombo");
        Assert.Equal(HttpStatusCode.OK, browse.StatusCode);
        var body = await browse.Content.ReadAsStringAsync();
        Assert.Contains(created.Id.ToString(), body);
        Assert.DoesNotContain("email", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phoneNumber", body, StringComparison.OrdinalIgnoreCase);
        using var noMatch = await _guest.GetAsync($"{path}?search=unmatched-{Guid.NewGuid():N}");
        Assert.Equal(0, (await noMatch.Content.ReadFromJsonAsync<CommunityRequestPage>())!.TotalCount);

        var offeredListing = await CreateListingAsync(other, Request(categoryId, "Project sewing kit"));
        var offerInput = new CommunityOfferInput { ListingId = offeredListing.Id,
            Message = "You may use my sewing kit for the project." };
        using var anonymousOffer = await _guest.PostAsJsonAsync($"{path}/{created.Id}/offers", offerInput);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousOffer.StatusCode);
        using var ownerOffer = await requester.PostAsJsonAsync($"{path}/{created.Id}/offers", offerInput);
        Assert.Equal(HttpStatusCode.BadRequest, ownerOffer.StatusCode);
        using var wrongListing = await outsider.PostAsJsonAsync($"{path}/{created.Id}/offers", new CommunityOfferInput
        {
            ListingId = offeredListing.Id, Message = "I cannot offer another member's item."
        });
        Assert.Equal(HttpStatusCode.BadRequest, wrongListing.StatusCode);
        using var offer = await other.PostAsJsonAsync($"{path}/{created.Id}/offers", offerInput);
        Assert.Equal(HttpStatusCode.OK, offer.StatusCode);
        var offerBody = await offer.Content.ReadFromJsonAsync<JsonElement>();
        var threadId = offerBody.GetProperty("threadId").GetGuid();
        var activeOffers = await other.GetFromJsonAsync<CommunityOfferResponse[]>($"{path}/offers/mine");
        var activeOffer = Assert.Single(activeOffers!);
        Assert.Equal(offeredListing.Id, activeOffer.ListingId);
        using var duplicateOffer = await other.PostAsJsonAsync($"{path}/{created.Id}/offers", offerInput);
        Assert.Equal(HttpStatusCode.Conflict, duplicateOffer.StatusCode);
        var conversation = await requester.GetFromJsonAsync<DirectMessagePage>($"/api/messages/threads/{threadId}");
        Assert.NotNull(conversation);
        Assert.Contains(conversation.Items, message => message.Body.Contains("Sewing machine"));
        var borrowStart = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var borrow = await CreateBorrowAsync(requester, offeredListing.Id, borrowStart, borrowStart.AddDays(2));
        using var approvedBorrow = await other.PostAsync($"/api/borrowing/{borrow.Id}/approve", null);
        using var handedOver = await other.PostAsync($"/api/borrowing/{borrow.Id}/handover/confirm-owner", null);
        Assert.Equal(HttpStatusCode.OK, approvedBorrow.StatusCode);
        Assert.Equal(HttpStatusCode.OK, handedOver.StatusCode);
        using var onLoanOffer = await other.PostAsJsonAsync($"{path}/{created.Id}/offers", offerInput);
        Assert.Equal(HttpStatusCode.Conflict, onLoanOffer.StatusCode);
        using var wrongWithdraw = await outsider.PostAsync($"{path}/offers/{activeOffer.Id}/withdraw", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongWithdraw.StatusCode);
        using var withdraw = await other.PostAsync($"{path}/offers/{activeOffer.Id}/withdraw", null);
        Assert.Equal(HttpStatusCode.NoContent, withdraw.StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<CommunityOfferResponse[]>($"{path}/offers/mine"))!);

        using var denied = await other.PostAsync($"{path}/{created.Id}/close", null);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        using var close = await requester.PostAsync($"{path}/{created.Id}/close", null);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        using var closedOffer = await other.PostAsJsonAsync($"{path}/{created.Id}/offers", offerInput);
        Assert.Equal(HttpStatusCode.NotFound, closedOffer.StatusCode);
        var mine = await requester.GetFromJsonAsync<CommunityRequestPage>($"{path}/mine");
        Assert.True(Assert.Single(mine!.Items, item => item.Id == created.Id).IsClosed);
        using var closedBrowse = await _guest.GetAsync($"{path}?search=sewing");
        Assert.DoesNotContain(created.Id.ToString(), await closedBrowse.Content.ReadAsStringAsync());
        using var reopen = await requester.PostAsync($"{path}/{created.Id}/reopen", null);
        Assert.Equal(HttpStatusCode.OK, reopen.StatusCode);
        using var reopenedBrowse = await _guest.GetAsync($"{path}?search=sewing");
        Assert.Contains(created.Id.ToString(), await reopenedBrowse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Categories_PublicCatalogIncludesSeedsAndExcludesInactiveCategories()
    {
        var inactive = await AddCategoryAsync(active: false);

        var categories = await _guest.GetFromJsonAsync<CategoryResponse[]>("/api/categories");

        Assert.NotNull(categories);
        Assert.Contains(categories, category => category.Name == "Tools & DIY");
        Assert.Contains(categories, category => category.Name == "Books & Learning");
        Assert.DoesNotContain(categories, category => category.Id == inactive);
        Assert.Equal(categories.OrderBy(category => category.Name, StringComparer.Ordinal), categories);
    }

    [Fact]
    public async Task Listings_AnonymousUsersCannotWriteOrAccessOwnerListings()
    {
        using var create = await _guest.PostAsJsonAsync(ListingsPath, Request(await CategoryAsync()));
        using var edit = await _guest.PutAsJsonAsync($"{ListingsPath}/{Guid.NewGuid()}", Request(Guid.NewGuid()));
        using var archive = await _guest.DeleteAsync($"{ListingsPath}/{Guid.NewGuid()}");
        using var mine = await _guest.GetAsync($"{ListingsPath}/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, archive.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, mine.StatusCode);
    }

    [Fact]
    public async Task Listings_CreatorOwnsListingAndGuestsSeeOnlyPublicFields()
    {
        var (ownerId, client) = await SignInAsync();
        using var owner = client;
        var categoryId = await CategoryAsync();
        using var create = await owner.PostAsJsonAsync(ListingsPath, new
        {
            OwnerId = Guid.NewGuid(),
            CategoryId = categoryId,
            Title = "  Garden shears  ",
            Description = "  Clean and in good condition.  ",
            Condition = "Good",
            ListingType = "Borrow",
            City = " Colombo ",
            PhoneNumber = "+12025550123",
            Address = "Private information"
        });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var listing = await create.Content.ReadFromJsonAsync<ListingResponse>();
        Assert.NotNull(listing);
        Assert.Equal(ownerId, listing.OwnerId);
        Assert.Equal(categoryId, listing.CategoryId);
        Assert.Equal("Garden shears", listing.Title);
        Assert.Equal("Colombo", listing.City);
        Assert.Equal(ListingStatus.Available, listing.Status);
        Assert.EndsWith($"{ListingsPath}/{listing.Id}", create.Headers.Location?.ToString());

        using var publicResponse = await _guest.GetAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        var payload = await publicResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Good", payload.GetProperty("condition").GetString());
        Assert.Equal("Borrow", payload.GetProperty("listingType").GetString());
        Assert.False(payload.TryGetProperty("email", out _));
        Assert.False(payload.TryGetProperty("phoneNumber", out _));
        Assert.False(payload.TryGetProperty("address", out _));
    }

    [Fact]
    public async Task Listings_OnlyOwnersCanEditOrArchiveAndListTheirOwnItems()
    {
        var (ownerId, ownerClient) = await SignInAsync();
        var (otherId, otherClient) = await SignInAsync();
        using var owner = ownerClient;
        using var other = otherClient;
        var categoryId = await CategoryAsync();
        var listing = await CreateListingAsync(owner, Request(categoryId));
        var otherListing = await CreateListingAsync(other, Request(categoryId, "Other member's item"));
        var idPath = $"{ListingsPath}/{listing.Id}";

        using var deniedEdit = await other.PutAsJsonAsync(idPath, Request(categoryId, "Wrong owner"));
        using var deniedArchive = await other.DeleteAsync(idPath);
        Assert.Equal(HttpStatusCode.NotFound, deniedEdit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deniedArchive.StatusCode);

        using var update = await owner.PutAsJsonAsync(idPath, Request(categoryId, "Updated listing", available: false));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var edited = await update.Content.ReadFromJsonAsync<ListingResponse>();
        Assert.NotNull(edited);
        Assert.Equal(ownerId, edited.OwnerId);
        Assert.Equal("Updated listing", edited.Title);
        Assert.Equal(ListingStatus.Unavailable, edited.Status);

        var mine = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        var theirs = await other.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        Assert.Equal(listing.Id, Assert.Single(mine!.Items).Id);
        Assert.Equal(otherListing.Id, Assert.Single(theirs!.Items).Id);
        Assert.Equal(otherId, theirs.Items[0].OwnerId);
    }

    [Fact]
    public async Task Listings_ArchiveHidesTheItemAndPreventsAStaleWriteFromRestoringIt()
    {
        var (_, client) = await SignInAsync();
        using var owner = client;
        var categoryId = await CategoryAsync();
        var title = $"Archive-{Guid.NewGuid():N}";
        var listing = await CreateListingAsync(owner, Request(categoryId, title));
        var idPath = $"{ListingsPath}/{listing.Id}";

        await using var staleContext = _database.CreateContext();
        var staleListing = await staleContext.ItemListings.SingleAsync(item => item.Id == listing.Id);
        using var archive = await owner.DeleteAsync(idPath);
        using var repeat = await owner.DeleteAsync(idPath);
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);

        staleListing.Status = ListingStatus.Unavailable;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => staleContext.SaveChangesAsync());

        using var guestLookup = await _guest.GetAsync(idPath);
        using var edit = await owner.PutAsJsonAsync(idPath, Request(categoryId));
        var publicPage = await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?search={title}");
        var ownerPage = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        Assert.Equal(HttpStatusCode.NotFound, guestLookup.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Empty(publicPage!.Items);
        Assert.Equal(ListingStatus.Archived, Assert.Single(ownerPage!.Items).Status);
    }

    [Fact]
    public async Task Listings_OwnerCanRestoreArchivedListingWithItsPhoto()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, otherClient) = await SignInAsync();
        using var owner = ownerClient;
        using var other = otherClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync(), "Relistable item"));
        var path = $"{ListingsPath}/{listing.Id}";
        using var unavailable = await owner.PutAsJsonAsync(path, Request(listing.CategoryId, "Relistable item", available: false));
        Assert.Equal(HttpStatusCode.OK, unavailable.StatusCode);
        using var cannotRestoreUnavailable = await owner.PostAsync($"{path}/restore", null);
        Assert.Equal(HttpStatusCode.Conflict, cannotRestoreUnavailable.StatusCode);
        using var available = await owner.PutAsJsonAsync(path, Request(listing.CategoryId, "Relistable item"));
        Assert.Equal(HttpStatusCode.OK, available.StatusCode);
        using var photo = await UploadPhotoAsync(owner, $"{path}/photo", PngWithMetadata());
        Assert.Equal(HttpStatusCode.NoContent, photo.StatusCode);
        using var archive = await owner.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);

        using var strangerRestore = await other.PostAsync($"{path}/restore", null);
        Assert.Equal(HttpStatusCode.NotFound, strangerRestore.StatusCode);
        using var restore = await owner.PostAsync($"{path}/restore", null);
        Assert.Equal(HttpStatusCode.NoContent, restore.StatusCode);
        using var repeat = await owner.PostAsync($"{path}/restore", null);
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);
        var ownerPage = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        Assert.True(Assert.Single(ownerPage!.Items).CanRestore);
        var publicListing = await _guest.GetFromJsonAsync<ListingResponse>(path);
        Assert.Equal(ListingStatus.Available, publicListing!.Status);
        Assert.True(publicListing.HasPhoto);
        using var publicPhoto = await _guest.GetAsync($"{path}/photo");
        Assert.Equal(HttpStatusCode.OK, publicPhoto.StatusCode);
    }

    [Fact]
    public async Task Listings_SearchUsesLiteralCaseInsensitiveTextAndFiltersAndPaginates()
    {
        var (_, client) = await SignInAsync();
        using var owner = client;
        var tools = await CategoryAsync();
        var books = await CategoryAsync("Books & Learning");
        var key = $"Find-{Guid.NewGuid():N}";
        var first = await CreateListingAsync(owner, Request(tools, $"{key} 50% drill"));
        var second = await CreateListingAsync(owner, Request(tools, $"{key} 50 spare bits"));
        var unavailable = await CreateListingAsync(owner, Request(books, $"{key} unused book", ListingType.Donate, "Kandy", false));

        var literal = await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?search={Uri.EscapeDataString($"{key} 50%")}");
        Assert.Equal(first.Id, Assert.Single(literal!.Items).Id);

        var availableFilter = $"{ListingsPath}?search={key.ToUpperInvariant()}&categoryId={tools}&listingType=Borrow&city=colombo&isAvailable=true&pageSize=1";
        var pageOne = await _guest.GetFromJsonAsync<ListingPage>(availableFilter);
        var pageTwo = await _guest.GetFromJsonAsync<ListingPage>($"{availableFilter}&page=2");
        var pastEnd = await _guest.GetFromJsonAsync<ListingPage>($"{availableFilter}&page={int.MaxValue}");
        Assert.Equal(2, pageOne!.TotalCount);
        Assert.Equal(second.Id, Assert.Single(pageOne.Items).Id);
        Assert.Equal(first.Id, Assert.Single(pageTwo!.Items).Id);
        Assert.Empty(pastEnd!.Items);

        var donations = await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?search={key}&categoryId={books}&listingType=Donate&city=kandy&isAvailable=false");
        Assert.Equal(unavailable.Id, Assert.Single(donations!.Items).Id);
    }

    [Fact]
    public async Task Listings_RejectsInvalidCategoriesAndInvalidFilters()
    {
        var (_, client) = await SignInAsync();
        using var owner = client;
        var inactive = await AddCategoryAsync(active: false);
        using var unknownCategory = await owner.PostAsJsonAsync(ListingsPath, Request(Guid.NewGuid()));
        using var disabledCategory = await owner.PostAsJsonAsync(ListingsPath, Request(inactive));
        using var invalidCondition = await owner.PostAsJsonAsync(ListingsPath, new
        {
            CategoryId = await CategoryAsync(), Title = "Item", Description = "Description",
            Condition = 99, ListingType = "Exchange", City = "Colombo"
        });
        using var invalidPage = await _guest.GetAsync($"{ListingsPath}?pageSize=101");
        using var invalidType = await _guest.GetAsync($"{ListingsPath}?listingType=99");

        Assert.Equal(HttpStatusCode.BadRequest, unknownCategory.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, disabledCategory.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidCondition.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidType.StatusCode);
    }

    [Fact]
    public async Task Listings_DisabledOwnersAndCategoriesAreHiddenFromGuests()
    {
        var (ownerId, client) = await SignInAsync();
        using var owner = client;
        var categoryId = await AddCategoryAsync(active: true);
        var key = $"Hidden-{Guid.NewGuid():N}";
        var uncategorized = await CreateListingAsync(owner, Request(categoryId, $"{key} category"));
        var disabledOwner = await CreateListingAsync(owner, Request(await CategoryAsync(), $"{key} owner"));
        await using var context = _database.CreateContext();
        await context.ItemCategories.Where(category => category.Id == categoryId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(category => category.IsActive, false));

        using var hiddenCategory = await _guest.GetAsync($"{ListingsPath}/{uncategorized.Id}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenCategory.StatusCode);
        var mine = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        Assert.Contains(mine!.Items, listing => listing.Id == uncategorized.Id);

        await context.Users.Where(user => user.Id == ownerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.IsActive, false));
        using var hiddenOwner = await _guest.GetAsync($"{ListingsPath}/{disabledOwner.Id}");
        var publicPage = await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?search={key}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenOwner.StatusCode);
        Assert.Empty(publicPage!.Items);
    }

    [Fact]
    public async Task Wishlist_RequiresAuthenticationAndKeepsSavesPrivateAndIdempotent()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, saverClient) = await SignInAsync();
        using var owner = ownerClient;
        using var saver = saverClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync(), $"Saved-{Guid.NewGuid():N}"));
        var path = $"/api/wishlist/{listing.Id}";

        using var guestSave = await _guest.PutAsync(path, null);
        using var guestRead = await _guest.GetAsync("/api/wishlist");
        using var ownerSave = await owner.PutAsync(path, null);
        using var save = await saver.PutAsync(path, null);
        using var saveAgain = await saver.PutAsync(path, null);
        Assert.Equal(HttpStatusCode.Unauthorized, guestSave.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, guestRead.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ownerSave.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, saveAgain.StatusCode);

        var saved = await saver.GetFromJsonAsync<ListingPage>("/api/wishlist");
        var owners = await owner.GetFromJsonAsync<ListingPage>("/api/wishlist");
        var status = await saver.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(listing.Id, Assert.Single(saved!.Items).Id);
        Assert.Empty(owners!.Items);
        Assert.True(status.GetProperty("isSaved").GetBoolean());

        using var remove = await saver.DeleteAsync(path);
        using var removeAgain = await saver.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removeAgain.StatusCode);
        Assert.Empty((await saver.GetFromJsonAsync<ListingPage>("/api/wishlist"))!.Items);
    }

    [Fact]
    public async Task Wishlist_ArchivedItemsDisappearWithoutExposingPrivateListings()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, saverClient) = await SignInAsync();
        using var owner = ownerClient;
        using var saver = saverClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        using var save = await saver.PutAsync($"/api/wishlist/{listing.Id}", null);
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);

        using var archive = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        var saved = await saver.GetFromJsonAsync<ListingPage>("/api/wishlist");
        using var resave = await saver.PutAsync($"/api/wishlist/{listing.Id}", null);
        Assert.Empty(saved!.Items);
        Assert.Equal(HttpStatusCode.NotFound, resave.StatusCode);
    }

    [Fact]
    public async Task ListingPhoto_IsOwnerOnly_StripsMetadataAndDisappearsAfterArchive()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, otherClient) = await SignInAsync();
        using var owner = ownerClient;
        using var other = otherClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var photoPath = $"{ListingsPath}/{listing.Id}/photo";
        var png = PngWithMetadata();

        using var guestUpload = await UploadPhotoAsync(_guest, photoPath, png);
        using var otherUpload = await UploadPhotoAsync(other, photoPath, png);
        using var invalidUpload = await UploadPhotoAsync(owner, photoPath, Encoding.UTF8.GetBytes("<svg></svg>"));
        using var saved = await UploadPhotoAsync(owner, photoPath, png);
        Assert.Equal(HttpStatusCode.Unauthorized, guestUpload.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherUpload.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidUpload.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);

        var publicListing = await _guest.GetFromJsonAsync<ListingResponse>($"{ListingsPath}/{listing.Id}");
        Assert.True(publicListing!.HasPhoto);
        using var publicPhoto = await _guest.GetAsync(photoPath);
        Assert.Equal(HttpStatusCode.OK, publicPhoto.StatusCode);
        Assert.Equal("image/png", publicPhoto.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", publicPhoto.Headers.GetValues("X-Content-Type-Options").Single());
        var image = await publicPhoto.Content.ReadAsByteArrayAsync();
        Assert.DoesNotContain("private-location", Encoding.ASCII.GetString(image));
        Assert.True(image.Length < png.Length);

        using var archive = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        using var hidden = await _guest.GetAsync(photoPath);
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Fact]
    public async Task ListingPhoto_OwnerCanReplaceAndRemoveButArchivedListingsCannotChange()
    {
        var (_, ownerClient) = await SignInAsync();
        using var owner = ownerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var path = $"{ListingsPath}/{listing.Id}/photo";
        using var first = await UploadPhotoAsync(owner, path, PngWithMetadata());
        using var replace = await UploadPhotoAsync(owner, path, PngWithMetadata());
        using var remove = await owner.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, replace.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.False((await _guest.GetFromJsonAsync<ListingResponse>($"{ListingsPath}/{listing.Id}"))!.HasPhoto);

        using var archive = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        using var uploadAfterArchive = await UploadPhotoAsync(owner, path, PngWithMetadata());
        Assert.Equal(HttpStatusCode.NotFound, uploadAfterArchive.StatusCode);
    }

    [Fact]
    public async Task PublicProfiles_RequireExplicitPublicDetailsAndNeverExposeContactInformation()
    {
        var (ownerId, ownerClient) = await SignInAsync();
        using var owner = ownerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var path = $"/api/users/{ownerId}/profile";
        var initial = await _guest.GetFromJsonAsync<PublicProfileResponse>(path);
        Assert.Equal("ShareCircle member", initial!.DisplayName);
        Assert.Null(initial.Bio);
        Assert.Null(initial.City);
        Assert.Equal(1, initial.PublicListingCount);
        Assert.Equal(0, initial.CompletedHandovers);
        Assert.Equal(0, initial.ReviewCount);
        Assert.Null(initial.TrustScore);

        using var guestUpdate = await _guest.PutAsJsonAsync("/api/users/me/public-profile", new PublicProfileRequest
        {
            DisplayName = "Impostor"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, guestUpdate.StatusCode);

        using var update = await owner.PutAsJsonAsync("/api/users/me/public-profile", new PublicProfileRequest
        {
            DisplayName = "  Community Maker  ", Bio = "  I share tools.  ", City = "  Colombo  "
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var edited = await update.Content.ReadFromJsonAsync<PublicProfileResponse>();
        Assert.Equal("Community Maker", edited!.DisplayName);
        Assert.Equal("I share tools.", edited.Bio);
        Assert.Equal("Colombo", edited.City);

        using var publicResponse = await _guest.GetAsync(path);
        var payload = await publicResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        Assert.False(payload.TryGetProperty("email", out _));
        Assert.False(payload.TryGetProperty("phoneNumber", out _));
        Assert.False(payload.TryGetProperty("firstName", out _));
        Assert.False(payload.TryGetProperty("lastName", out _));
        Assert.False(payload.TryGetProperty("passwordHash", out _));

        var publicListings = await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?ownerId={ownerId}");
        Assert.Equal(listing.Id, Assert.Single(publicListings!.Items).Id);

        using var invalid = await owner.PutAsJsonAsync("/api/users/me/public-profile", new PublicProfileRequest
        {
            DisplayName = new string('x', 81)
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("Community Maker", (await _guest.GetFromJsonAsync<PublicProfileResponse>(path))!.DisplayName);
    }

    [Fact]
    public async Task PublicProfiles_HideDisabledAndUnverifiedUsersAndTheirListings()
    {
        var (ownerId, ownerClient) = await SignInAsync();
        using var owner = ownerClient;
        await CreateListingAsync(owner, Request(await CategoryAsync()));
        var path = $"/api/users/{ownerId}/profile";
        await using var context = _database.CreateContext();

        await context.Users.Where(user => user.Id == ownerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.PhoneNumberConfirmed, false));
        using var unverified = await _guest.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, unverified.StatusCode);
        Assert.Empty((await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?ownerId={ownerId}"))!.Items);

        await context.Users.Where(user => user.Id == ownerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.PhoneNumberConfirmed, true)
                .SetProperty(user => user.IsActive, false));
        using var disabled = await _guest.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, disabled.StatusCode);
    }

    [Fact]
    public async Task BorrowingPhoto_IsAvailableOnlyToParticipantsEvenAfterListingIsArchived()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, borrowerClient) = await SignInAsync();
        var (_, strangerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        using var stranger = strangerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        using var upload = await UploadPhotoAsync(owner, $"{ListingsPath}/{listing.Id}/photo", PngWithMetadata());
        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);

        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);
        using var create = await borrower.PostAsJsonAsync("/api/borrowing", new CreateBorrowRequest
        {
            ListingId = listing.Id, StartDate = start, EndDate = start.AddDays(2)
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var request = (await create.Content.ReadFromJsonAsync<BorrowRequestResponse>())!;
        var path = $"/api/borrowing/{request.Id}/photo";

        using var guestPhoto = await _guest.GetAsync(path);
        using var strangerPhoto = await stranger.GetAsync(path);
        using var ownerPhoto = await owner.GetAsync(path);
        using var borrowerPhoto = await borrower.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, guestPhoto.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, strangerPhoto.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ownerPhoto.StatusCode);
        Assert.Equal(HttpStatusCode.OK, borrowerPhoto.StatusCode);
        Assert.Equal("image/png", borrowerPhoto.Content.Headers.ContentType?.MediaType);

        using var decline = await owner.PostAsync($"/api/borrowing/{request.Id}/decline", null);
        Assert.Equal(HttpStatusCode.OK, decline.StatusCode);
        using var archive = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        using var publicPhoto = await _guest.GetAsync($"{ListingsPath}/{listing.Id}/photo");
        using var privatePhoto = await borrower.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, publicPhoto.StatusCode);
        Assert.Equal(HttpStatusCode.OK, privatePhoto.StatusCode);
    }

    [Fact]
    public async Task Borrowing_ValidatesDatesListingAndParticipantsAndKeepsRequestsPrivate()
    {
        var (ownerId, ownerClient) = await SignInAsync();
        var (borrowerId, borrowerClient) = await SignInAsync();
        var (_, strangerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        using var stranger = strangerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);
        var input = new CreateBorrowRequest { ListingId = listing.Id, StartDate = start, EndDate = start.AddDays(3) };

        using var guestCreate = await _guest.PostAsJsonAsync("/api/borrowing", input);
        using var ownCreate = await owner.PostAsJsonAsync("/api/borrowing", input);
        using var badDates = await borrower.PostAsJsonAsync("/api/borrowing", new CreateBorrowRequest
        {
            ListingId = listing.Id, StartDate = start, EndDate = start
        });
        Assert.Equal(HttpStatusCode.Unauthorized, guestCreate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ownCreate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badDates.StatusCode);

        using var create = await borrower.PostAsJsonAsync("/api/borrowing", input);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var request = await create.Content.ReadFromJsonAsync<BorrowRequestResponse>();
        Assert.NotNull(request);
        Assert.Equal(ownerId, request.OwnerId);
        Assert.Equal(borrowerId, request.BorrowerId);
        Assert.Equal(BorrowRequestStatus.Pending, request.Status);

        using var duplicate = await borrower.PostAsJsonAsync("/api/borrowing", input);
        using var strangerApprove = await stranger.PostAsync($"/api/borrowing/{request.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, strangerApprove.StatusCode);

        var outgoing = await borrower.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/outgoing");
        var incoming = await owner.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/incoming");
        var strangers = await stranger.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/incoming");
        Assert.Equal(request.Id, Assert.Single(outgoing!.Items).Id);
        Assert.Equal(request.Id, Assert.Single(incoming!.Items).Id);
        Assert.Empty(strangers!.Items);

        using var decline = await owner.PostAsync($"/api/borrowing/{request.Id}/decline", null);
        Assert.Equal(HttpStatusCode.OK, decline.StatusCode);
        Assert.Equal(BorrowRequestStatus.Declined,
            (await decline.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.Status);
        using var repeat = await owner.PostAsync($"/api/borrowing/{request.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, repeat.StatusCode);
    }

    [Fact]
    public async Task Borrowing_ListsFilterGroupsBeforePagination()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, borrowerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        var category = await CategoryAsync();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var pendingListing = await CreateListingAsync(owner, Request(category));
        var approvedListing = await CreateListingAsync(owner, Request(category));
        var declinedListing = await CreateListingAsync(owner, Request(category));
        var pending = await CreateBorrowAsync(borrower, pendingListing.Id, start, start.AddDays(2));
        var approved = await CreateBorrowAsync(borrower, approvedListing.Id, start, start.AddDays(2));
        var declined = await CreateBorrowAsync(borrower, declinedListing.Id, start, start.AddDays(2));
        using var approve = await owner.PostAsync($"/api/borrowing/{approved.Id}/approve", null);
        using var decline = await owner.PostAsync($"/api/borrowing/{declined.Id}/decline", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        Assert.Equal(HttpStatusCode.OK, decline.StatusCode);

        var outgoing = await borrower.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/outgoing?group=Ongoing&pageSize=1");
        var incoming = await owner.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/incoming?group=Ongoing&pageSize=1&page=2");
        var closed = await borrower.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/outgoing?group=Closed");
        var completed = await borrower.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/outgoing?group=Completed");
        var all = await borrower.GetFromJsonAsync<BorrowRequestPage>("/api/borrowing/outgoing");

        Assert.Equal(2, outgoing!.TotalCount);
        Assert.Single(outgoing.Items);
        Assert.Contains(outgoing.Items[0].Id, new[] { pending.Id, approved.Id });
        Assert.Equal(2, incoming!.TotalCount);
        Assert.Single(incoming.Items);
        Assert.NotEqual(outgoing.Items[0].Id, incoming.Items[0].Id);
        Assert.Equal(declined.Id, Assert.Single(closed!.Items).Id);
        Assert.Empty(completed!.Items);
        Assert.Equal(3, all!.TotalCount);
    }

    [Fact]
    public async Task Borrowing_ApprovedRangesCannotOverlapAndArchiveWaitsForCancellation()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, firstClient) = await SignInAsync();
        var (_, secondClient) = await SignInAsync();
        using var owner = ownerClient;
        using var firstBorrower = firstClient;
        using var secondBorrower = secondClient;
        var category = await CategoryAsync();
        var listing = await CreateListingAsync(owner, Request(category));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var first = await CreateBorrowAsync(firstBorrower, listing.Id, start, start.AddDays(3));
        var overlapping = await CreateBorrowAsync(secondBorrower, listing.Id, start.AddDays(2), start.AddDays(5));
        var adjacent = await CreateBorrowAsync(secondBorrower, listing.Id, start.AddDays(3), start.AddDays(6));

        await using var staleContext = _database.CreateContext();
        var staleListing = await staleContext.ItemListings.SingleAsync(item => item.Id == listing.Id);
        using var firstApproval = await owner.PostAsync($"/api/borrowing/{first.Id}/approve", null);
        using var conflict = await owner.PostAsync($"/api/borrowing/{overlapping.Id}/approve", null);
        using var adjacentApproval = await owner.PostAsync($"/api/borrowing/{adjacent.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, firstApproval.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(HttpStatusCode.OK, adjacentApproval.StatusCode);
        staleListing.Status = ListingStatus.Archived;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => staleContext.SaveChangesAsync());

        using var archiveBlocked = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        using var unavailableBlocked = await owner.PutAsJsonAsync($"{ListingsPath}/{listing.Id}",
            Request(category, available: false));
        Assert.Equal(HttpStatusCode.Conflict, archiveBlocked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, unavailableBlocked.StatusCode);

        using var cancelFirst = await firstBorrower.PostAsync($"/api/borrowing/{first.Id}/cancel", null);
        using var cancelAdjacent = await owner.PostAsync($"/api/borrowing/{adjacent.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelFirst.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cancelAdjacent.StatusCode);
        using var archive = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
    }

    [Fact]
    public async Task Borrowing_ConcurrentApprovalsAllowOnlyOneOverlappingReservation()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, firstClient) = await SignInAsync();
        var (_, secondClient) = await SignInAsync();
        using var owner = ownerClient;
        using var firstBorrower = firstClient;
        using var secondBorrower = secondClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(4);
        var first = await CreateBorrowAsync(firstBorrower, listing.Id, start, start.AddDays(2));
        var second = await CreateBorrowAsync(secondBorrower, listing.Id, start.AddDays(1), start.AddDays(3));

        var results = await Task.WhenAll(
            owner.PostAsync($"/api/borrowing/{first.Id}/approve", null),
            owner.PostAsync($"/api/borrowing/{second.Id}/approve", null));
        try
        {
            Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        }
        finally
        {
            foreach (var response in results) response.Dispose();
        }
    }

    [Fact]
    public async Task Borrowing_HandoverAndReturnRequireTheCorrectParticipantAndOrder()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, borrowerClient) = await SignInAsync();
        var (_, strangerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        using var stranger = strangerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var request = await CreateBorrowAsync(borrower, listing.Id, start, start.AddDays(2));
        var overlapping = await CreateBorrowAsync(stranger, listing.Id, start, start.AddDays(2));
        var path = $"/api/borrowing/{request.Id}";

        var initialHistory = await _guest.GetFromJsonAsync<ListingHistory>($"{ListingsPath}/{listing.Id}/history");
        Assert.Equal("Listed", Assert.Single(initialHistory!.Events).Type);

        using var approve = await owner.PostAsync($"{path}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        Assert.Equal(BorrowingTransactionStatus.Reserved,
            (await approve.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.TransactionStatus);
        using var prematureReceipt = await borrower.PostAsync($"{path}/handover/confirm-receipt", null);
        using var wrongOwner = await stranger.PostAsync($"{path}/handover/confirm-owner", null);
        Assert.Equal(HttpStatusCode.Conflict, prematureReceipt.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, wrongOwner.StatusCode);

        using var handover = await owner.PostAsync($"{path}/handover/confirm-owner", null);
        Assert.Equal(HttpStatusCode.OK, handover.StatusCode);
        Assert.True((await handover.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.OwnerHandoverConfirmed);
        Assert.True((await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine"))!.Items
            .Single(item => item.Id == listing.Id).IsOnLoan);
        using var blockedWhileOnLoan = await stranger.PostAsJsonAsync("/api/borrowing", new CreateBorrowRequest
        {
            ListingId = listing.Id, StartDate = start.AddDays(10), EndDate = start.AddDays(12)
        });
        Assert.Equal(HttpStatusCode.Conflict, blockedWhileOnLoan.StatusCode);
        using var duplicateHandover = await owner.PostAsync($"{path}/handover/confirm-owner", null);
        Assert.Equal(HttpStatusCode.Conflict, duplicateHandover.StatusCode);
        using var receipt = await borrower.PostAsync($"{path}/handover/confirm-receipt", null);
        Assert.Equal(BorrowingTransactionStatus.Active,
            (await receipt.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.TransactionStatus);
        var ownerListingsOnLoan = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        var activeHistory = await _guest.GetFromJsonAsync<ListingHistory>($"{ListingsPath}/{listing.Id}/history");
        Assert.Contains(activeHistory!.Events, entry => entry.Type == "Borrowed");
        Assert.DoesNotContain(activeHistory.Events, entry => entry.Type == "Returned");
        Assert.True(ownerListingsOnLoan!.Items.Single(item => item.Id == listing.Id).IsOnLoan);
        Assert.True((await _guest.GetFromJsonAsync<ListingResponse>($"{ListingsPath}/{listing.Id}"))!.IsOnLoan);
        Assert.DoesNotContain((await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?isAvailable=true"))!.Items,
            item => item.Id == listing.Id);
        Assert.Contains((await _guest.GetFromJsonAsync<ListingPage>($"{ListingsPath}?isAvailable=false"))!.Items,
            item => item.Id == listing.Id);
        using var cancelActive = await borrower.PostAsync($"{path}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, cancelActive.StatusCode);
        using var wrongReturn = await owner.PostAsync($"{path}/return/request", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongReturn.StatusCode);

        using var startReturn = await borrower.PostAsync($"{path}/return/request", null);
        Assert.Equal(BorrowingTransactionStatus.ReturnPending,
            (await startReturn.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.TransactionStatus);
        Assert.True((await _guest.GetFromJsonAsync<ListingResponse>($"{ListingsPath}/{listing.Id}"))!.IsOnLoan);
        using var wrongConfirmation = await borrower.PostAsync($"{path}/return/confirm", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongConfirmation.StatusCode);
        using var finish = await owner.PostAsync($"{path}/return/confirm", null);
        var completed = await finish.Content.ReadFromJsonAsync<BorrowRequestResponse>();
        Assert.Equal(HttpStatusCode.OK, finish.StatusCode);
        Assert.Equal(BorrowRequestStatus.Completed, completed!.Status);
        Assert.Equal(BorrowingTransactionStatus.Completed, completed.TransactionStatus);
        Assert.Equal(request.Id, Assert.Single((await borrower.GetFromJsonAsync<BorrowRequestPage>(
            "/api/borrowing/outgoing?group=Completed"))!.Items).Id);
        using var wrongReporter = await borrower.PostAsJsonAsync($"{path}/return/condition",
            new ReturnConditionInput { Condition = ItemCondition.Fair, Note = "A small scratch" });
        Assert.Equal(HttpStatusCode.NotFound, wrongReporter.StatusCode);
        using var invalidCondition = await owner.PostAsJsonAsync($"{path}/return/condition",
            new ReturnConditionInput { Condition = (ItemCondition)99 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCondition.StatusCode);
        using var report = await owner.PostAsJsonAsync($"{path}/return/condition",
            new ReturnConditionInput { Condition = ItemCondition.Fair, Note = "  A small scratch  " });
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        Assert.True((await report.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.ReturnConditionReported);
        using var repeatReport = await owner.PostAsJsonAsync($"{path}/return/condition",
            new ReturnConditionInput { Condition = ItemCondition.Good });
        Assert.Equal(HttpStatusCode.Conflict, repeatReport.StatusCode);
        using var wrongBorrowerReporter = await owner.PostAsJsonAsync($"{path}/return/condition/borrower",
            new ReturnConditionInput { Condition = ItemCondition.Good });
        Assert.Equal(HttpStatusCode.NotFound, wrongBorrowerReporter.StatusCode);
        using var borrowerReport = await borrower.PostAsJsonAsync($"{path}/return/condition/borrower",
            new ReturnConditionInput { Condition = ItemCondition.Good, Note = "  Returned clean  " });
        Assert.Equal(HttpStatusCode.OK, borrowerReport.StatusCode);
        Assert.True((await borrowerReport.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.BorrowerReturnConditionReported);
        using var repeatBorrowerReport = await borrower.PostAsJsonAsync($"{path}/return/condition/borrower",
            new ReturnConditionInput { Condition = ItemCondition.Poor });
        Assert.Equal(HttpStatusCode.Conflict, repeatBorrowerReport.StatusCode);
        var returnedHistory = await _guest.GetFromJsonAsync<ListingHistory>($"{ListingsPath}/{listing.Id}/history");
        Assert.Equal(5, returnedHistory!.Events.Count);
        Assert.Equal(ItemCondition.Fair, returnedHistory.Events.Single(entry => entry.Type == "Owner condition report").Condition);
        Assert.Equal("A small scratch", returnedHistory.Events.Single(entry => entry.Type == "Owner condition report").Note);
        Assert.Equal(ItemCondition.Good, returnedHistory.Events.Single(entry => entry.Type == "Borrower condition report").Condition);
        Assert.Equal("Returned clean", returnedHistory.Events.Single(entry => entry.Type == "Borrower condition report").Note);
        Assert.False((await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine"))!.Items
            .Single(item => item.Id == listing.Id).IsOnLoan);
        using var reopenedAfterReturn = await stranger.PostAsJsonAsync("/api/borrowing", new CreateBorrowRequest
        {
            ListingId = listing.Id, StartDate = start.AddDays(10), EndDate = start.AddDays(12)
        });
        Assert.Equal(HttpStatusCode.Created, reopenedAfterReturn.StatusCode);
        using var newApproval = await owner.PostAsync($"/api/borrowing/{overlapping.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, newApproval.StatusCode);
    }

    [Fact]
    public async Task Borrowing_QrReceiptRequiresOwnerIssuedCodeAndBorrowerAndRejectsReplay()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, borrowerClient) = await SignInAsync();
        var (_, strangerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        using var stranger = strangerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var request = await CreateBorrowAsync(borrower, listing.Id, start, start.AddDays(2));
        var path = $"/api/borrowing/{request.Id}";

        using var beforeApproval = await owner.GetAsync($"{path}/handover/qr");
        Assert.Equal(HttpStatusCode.NotFound, beforeApproval.StatusCode);
        using var approval = await owner.PostAsync($"{path}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);
        using var beforeHandover = await owner.GetAsync($"{path}/handover/qr");
        Assert.Equal(HttpStatusCode.NotFound, beforeHandover.StatusCode);
        using var handover = await owner.PostAsync($"{path}/handover/confirm-owner", null);
        Assert.Equal(HttpStatusCode.OK, handover.StatusCode);
        using var wrongIssuer = await borrower.GetAsync($"{path}/handover/qr");
        Assert.Equal(HttpStatusCode.NotFound, wrongIssuer.StatusCode);
        var qr = await owner.GetFromJsonAsync<BorrowHandoverQr>($"{path}/handover/qr");
        Assert.NotNull(qr);
        Assert.True(qr.ExpiresAt > DateTimeOffset.UtcNow);

        using var wrongBorrower = await stranger.PostAsJsonAsync($"{path}/handover/qr/redeem", new RedeemBorrowHandoverQr(qr.Token));
        Assert.Equal(HttpStatusCode.NotFound, wrongBorrower.StatusCode);
        using var tampered = await borrower.PostAsJsonAsync($"{path}/handover/qr/redeem", new RedeemBorrowHandoverQr(qr.Token + "x"));
        Assert.Equal(HttpStatusCode.Conflict, tampered.StatusCode);
        using var redeemed = await borrower.PostAsJsonAsync($"{path}/handover/qr/redeem", new RedeemBorrowHandoverQr(qr.Token));
        Assert.Equal(HttpStatusCode.OK, redeemed.StatusCode);
        Assert.Equal(BorrowingTransactionStatus.Active,
            (await redeemed.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.TransactionStatus);
        using var replay = await borrower.PostAsJsonAsync($"{path}/handover/qr/redeem", new RedeemBorrowHandoverQr(qr.Token));
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        using var afterReceipt = await owner.GetAsync($"{path}/handover/qr");
        Assert.Equal(HttpStatusCode.NotFound, afterReceipt.StatusCode);
    }

    [Fact]
    public async Task Borrowing_QrReturnRequiresBorrowerIssuedCodeAndOwnerAndRejectsReplay()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, borrowerClient) = await SignInAsync();
        var (_, strangerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        using var stranger = strangerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var request = await CreateBorrowAsync(borrower, listing.Id, start, start.AddDays(2));
        var path = $"/api/borrowing/{request.Id}";

        using var approval = await owner.PostAsync($"{path}/approve", null);
        using var handover = await owner.PostAsync($"{path}/handover/confirm-owner", null);
        var handoverQr = await owner.GetFromJsonAsync<BorrowHandoverQr>($"{path}/handover/qr");
        Assert.NotNull(handoverQr);
        using var receipt = await borrower.PostAsync($"{path}/handover/confirm-receipt", null);
        Assert.Equal(HttpStatusCode.OK, receipt.StatusCode);
        using var beforeReturn = await borrower.GetAsync($"{path}/return/qr");
        Assert.Equal(HttpStatusCode.NotFound, beforeReturn.StatusCode);
        using var startReturn = await borrower.PostAsync($"{path}/return/request", null);
        Assert.Equal(HttpStatusCode.OK, startReturn.StatusCode);
        using var wrongIssuer = await owner.GetAsync($"{path}/return/qr");
        Assert.Equal(HttpStatusCode.NotFound, wrongIssuer.StatusCode);
        var qr = await borrower.GetFromJsonAsync<BorrowHandoverQr>($"{path}/return/qr");
        Assert.NotNull(qr);

        using var wrongPurpose = await owner.PostAsJsonAsync($"{path}/return/qr/redeem",
            new RedeemBorrowHandoverQr(handoverQr.Token));
        Assert.Equal(HttpStatusCode.Conflict, wrongPurpose.StatusCode);

        using var wrongRecipient = await stranger.PostAsJsonAsync($"{path}/return/qr/redeem", new RedeemBorrowHandoverQr(qr.Token));
        Assert.Equal(HttpStatusCode.NotFound, wrongRecipient.StatusCode);
        using var redeemed = await owner.PostAsJsonAsync($"{path}/return/qr/redeem", new RedeemBorrowHandoverQr(qr.Token));
        Assert.Equal(HttpStatusCode.OK, redeemed.StatusCode);
        Assert.Equal(BorrowRequestStatus.Completed,
            (await redeemed.Content.ReadFromJsonAsync<BorrowRequestResponse>())!.Status);
        using var replay = await owner.PostAsJsonAsync($"{path}/return/qr/redeem", new RedeemBorrowHandoverQr(qr.Token));
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
    }

    [Fact]
    public async Task Donations_OnlyOwnerCanApproveAndHandoverRequiresBothPeople()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, recipientClient) = await SignInAsync();
        var (_, otherClient) = await SignInAsync();
        using var owner = ownerClient;
        using var recipient = recipientClient;
        using var other = otherClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync(), type: ListingType.Donate));
        using var anonymous = await _guest.PostAsJsonAsync("/api/donations", new { listingId = listing.Id });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var request = await CreateDonationAsync(recipient, listing.Id);
        var competing = await CreateDonationAsync(other, listing.Id);
        var path = $"/api/donations/{request.Id}";

        Assert.DoesNotContain((await other.GetFromJsonAsync<DonationRequestPage>("/api/donations/outgoing"))!.Items,
            item => item.Id == request.Id);
        Assert.Empty((await other.GetFromJsonAsync<DonationRequestPage>("/api/donations/incoming"))!.Items);
        using var unrelatedCancel = await other.PostAsync($"{path}/cancel", null);
        Assert.Equal(HttpStatusCode.NotFound, unrelatedCancel.StatusCode);

        using var wrongApproval = await recipient.PostAsync($"{path}/approve", null);
        using var prematureReceipt = await recipient.PostAsync($"{path}/handover/confirm-receipt", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongApproval.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, prematureReceipt.StatusCode);
        using var approve = await owner.PostAsync($"{path}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        Assert.Equal(DonationRequestStatus.Approved,
            (await approve.Content.ReadFromJsonAsync<DonationRequestResponse>())!.Status);
        using var competingApproval = await owner.PostAsync($"/api/donations/{competing.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, competingApproval.StatusCode);
        using var archiveBlocked = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.Conflict, archiveBlocked.StatusCode);

        using var handover = await owner.PostAsync($"{path}/handover/confirm-owner", null);
        Assert.True((await handover.Content.ReadFromJsonAsync<DonationRequestResponse>())!.OwnerHandoverConfirmed);
        using var wrongReceipt = await other.PostAsync($"{path}/handover/confirm-receipt", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongReceipt.StatusCode);
        using var receipt = await recipient.PostAsync($"{path}/handover/confirm-receipt", null);
        Assert.Equal(DonationRequestStatus.Completed,
            (await receipt.Content.ReadFromJsonAsync<DonationRequestResponse>())!.Status);
        using var noLongerPublic = await _guest.GetAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NotFound, noLongerPublic.StatusCode);
        using var transferredRestore = await owner.PostAsync($"{ListingsPath}/{listing.Id}/restore", null);
        Assert.Equal(HttpStatusCode.Conflict, transferredRestore.StatusCode);
        var ownerDonations = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        Assert.False(Assert.Single(ownerDonations!.Items).CanRestore);
        using var cannotApproveAfterCompletion = await owner.PostAsync($"/api/donations/{competing.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, cannotApproveAfterCompletion.StatusCode);
    }

    [Fact]
    public async Task Reviews_RequireCompletedTransactionAndAppearOnPublicProfile()
    {
        var (ownerId, ownerClient) = await SignInAsync();
        var (recipientId, recipientClient) = await SignInAsync();
        var (_, outsiderClient) = await SignInAsync();
        using var owner = ownerClient;
        using var recipient = recipientClient;
        using var outsider = outsiderClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync(), type: ListingType.Donate));
        var donation = await CreateDonationAsync(recipient, listing.Id);
        var review = new CreateReviewRequest { TransactionType = "Donation", TransactionId = donation.Id,
            Rating = 5, Comment = "  Careful handover  " };
        using var anonymous = await _guest.PostAsJsonAsync("/api/reviews", review);
        using var premature = await recipient.PostAsJsonAsync("/api/reviews", review);
        using var unrelated = await outsider.PostAsJsonAsync("/api/reviews", review);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, premature.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unrelated.StatusCode);

        using var approve = await owner.PostAsync($"/api/donations/{donation.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        using var handover = await owner.PostAsync($"/api/donations/{donation.Id}/handover/confirm-owner", null);
        Assert.Equal(HttpStatusCode.OK, handover.StatusCode);
        using var receipt = await recipient.PostAsync($"/api/donations/{donation.Id}/handover/confirm-receipt", null);
        Assert.Equal(HttpStatusCode.OK, receipt.StatusCode);

        var opportunities = await recipient.GetFromJsonAsync<List<ReviewOpportunity>>("/api/reviews/opportunities");
        Assert.Contains(opportunities!, item => item.TransactionId == donation.Id && item.ReviewedUserId == ownerId);
        using var created = await recipient.PostAsJsonAsync("/api/reviews", review);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("Careful handover", (await created.Content.ReadFromJsonAsync<MemberReviewResponse>())!.Comment);
        using var duplicate = await recipient.PostAsJsonAsync("/api/reviews", review);
        Assert.NotEqual(HttpStatusCode.Created, duplicate.StatusCode);
        var page = await _guest.GetFromJsonAsync<MemberReviewPage>($"/api/reviews/members/{ownerId}");
        Assert.Equal(5, Assert.Single(page!.Items).Rating);
        Assert.Equal(5, page.AverageRating);
        var ownerImpact = await owner.GetFromJsonAsync<MemberDashboardResponse>("/api/dashboard");
        var recipientImpact = await recipient.GetFromJsonAsync<MemberDashboardResponse>("/api/dashboard");
        Assert.Equal(1, ownerImpact!.CompletedDonations);
        Assert.Equal(1, recipientImpact!.CompletedDonations);
        Assert.Equal(0, ownerImpact.CompletedBorrowing);
        Assert.Equal(0, ownerImpact.CompletedExchanges);
        Assert.Equal(1, ownerImpact.CompletedHandovers);
        var ownerProfile = await _guest.GetFromJsonAsync<PublicProfileResponse>($"/api/users/{ownerId}/profile");
        Assert.Equal(1, ownerProfile!.CompletedHandovers);
        Assert.Equal(1, ownerProfile.ReviewCount);
        Assert.Equal(64, ownerProfile.TrustScore);
        Assert.DoesNotContain((await recipient.GetFromJsonAsync<List<ReviewOpportunity>>("/api/reviews/opportunities"))!,
            item => item.TransactionId == donation.Id);
        Assert.NotEqual(ownerId, recipientId);
    }

    [Fact]
    public async Task Dashboard_OnlyShowsTheSignedInMembersActivity()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, recipientClient) = await SignInAsync();
        using var owner = ownerClient;
        using var recipient = recipientClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync(), type: ListingType.Donate));
        await CreateDonationAsync(recipient, listing.Id);
        using var anonymous = await _guest.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var ownerSummary = await owner.GetFromJsonAsync<MemberDashboardResponse>("/api/dashboard");
        var recipientSummary = await recipient.GetFromJsonAsync<MemberDashboardResponse>("/api/dashboard");
        Assert.Equal(1, ownerSummary!.ActiveListings);
        Assert.Equal(1, ownerSummary.IncomingDonations);
        Assert.Equal(0, recipientSummary!.ActiveListings);
        Assert.Equal(0, recipientSummary.IncomingDonations);
        Assert.Equal(1, recipientSummary.OutgoingRequests);
    }

    [Fact]
    public async Task Donations_CancelApprovedRequestReopensListingForAnotherRecipient()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, firstClient) = await SignInAsync();
        var (_, secondClient) = await SignInAsync();
        using var owner = ownerClient;
        using var first = firstClient;
        using var second = secondClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync(), type: ListingType.Donate));
        var firstRequest = await CreateDonationAsync(first, listing.Id);
        var secondRequest = await CreateDonationAsync(second, listing.Id);
        using var approval = await owner.PostAsync($"/api/donations/{firstRequest.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);
        using var cancelled = await first.PostAsync($"/api/donations/{firstRequest.Id}/cancel", null);
        Assert.Equal(DonationRequestStatus.Cancelled,
            (await cancelled.Content.ReadFromJsonAsync<DonationRequestResponse>())!.Status);
        using var anotherApproval = await owner.PostAsync($"/api/donations/{secondRequest.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, anotherApproval.StatusCode);
    }

    [Fact]
    public async Task Exchanges_TwoMembersConfirmAndBothListingsAreArchived()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, requesterClient) = await SignInAsync();
        var (_, otherClient) = await SignInAsync();
        using var owner = ownerClient;
        using var requester = requesterClient;
        using var other = otherClient;
        var category = await CategoryAsync();
        var wanted = await CreateListingAsync(owner, Request(category, "Owner item", ListingType.Exchange));
        var offered = await CreateListingAsync(requester, Request(category, "Requester item", ListingType.Exchange));
        var otherOffer = await CreateListingAsync(other, Request(category, "Other item", ListingType.Exchange));
        using var anonymous = await _guest.PostAsJsonAsync("/api/exchanges",
            new CreateExchangeRequest(wanted.Id, offered.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var request = await CreateExchangeAsync(requester, wanted.Id, offered.Id);
        var competing = await CreateExchangeAsync(other, wanted.Id, otherOffer.Id);
        var path = $"/api/exchanges/{request.Id}";

        Assert.DoesNotContain((await other.GetFromJsonAsync<ExchangeRequestPage>("/api/exchanges/outgoing"))!.Items,
            item => item.Id == request.Id);
        Assert.Empty((await other.GetFromJsonAsync<ExchangeRequestPage>("/api/exchanges/incoming"))!.Items);
        using var unrelatedCancel = await other.PostAsync($"{path}/cancel", null);
        Assert.Equal(HttpStatusCode.NotFound, unrelatedCancel.StatusCode);

        using var wrongApproval = await requester.PostAsync($"{path}/approve", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongApproval.StatusCode);
        using var approve = await owner.PostAsync($"{path}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        using var competingApproval = await owner.PostAsync($"/api/exchanges/{competing.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, competingApproval.StatusCode);
        using var ownerArchive = await owner.DeleteAsync($"{ListingsPath}/{wanted.Id}");
        using var requesterArchive = await requester.DeleteAsync($"{ListingsPath}/{offered.Id}");
        Assert.Equal(HttpStatusCode.Conflict, ownerArchive.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, requesterArchive.StatusCode);
        using var wrongConfirmation = await other.PostAsync($"{path}/confirm", null);
        Assert.Equal(HttpStatusCode.NotFound, wrongConfirmation.StatusCode);

        using var firstConfirmation = await requester.PostAsync($"{path}/confirm", null);
        var firstState = await firstConfirmation.Content.ReadFromJsonAsync<ExchangeRequestResponse>();
        Assert.Equal(ExchangeRequestStatus.Approved, firstState!.Status);
        Assert.True(firstState.RequesterConfirmed);
        Assert.False(firstState.OwnerConfirmed);
        using var cancelAfterHandover = await owner.PostAsync($"{path}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, cancelAfterHandover.StatusCode);
        using var finish = await owner.PostAsync($"{path}/confirm", null);
        Assert.Equal(ExchangeRequestStatus.Completed,
            (await finish.Content.ReadFromJsonAsync<ExchangeRequestResponse>())!.Status);
        using var wantedGone = await _guest.GetAsync($"{ListingsPath}/{wanted.Id}");
        using var offeredGone = await _guest.GetAsync($"{ListingsPath}/{offered.Id}");
        Assert.Equal(HttpStatusCode.NotFound, wantedGone.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, offeredGone.StatusCode);
        using var wantedRestore = await owner.PostAsync($"{ListingsPath}/{wanted.Id}/restore", null);
        using var offeredRestore = await requester.PostAsync($"{ListingsPath}/{offered.Id}/restore", null);
        Assert.Equal(HttpStatusCode.Conflict, wantedRestore.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, offeredRestore.StatusCode);
        Assert.False(Assert.Single((await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine"))!.Items).CanRestore);
        Assert.False(Assert.Single((await requester.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine"))!.Items).CanRestore);
    }

    [Fact]
    public async Task Exchanges_CancellingBeforeConfirmationReleasesBothListings()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, requesterClient) = await SignInAsync();
        using var owner = ownerClient;
        using var requester = requesterClient;
        var category = await CategoryAsync();
        var wanted = await CreateListingAsync(owner, Request(category, "Owner item", ListingType.Exchange));
        var offered = await CreateListingAsync(requester, Request(category, "Requester item", ListingType.Exchange));
        var request = await CreateExchangeAsync(requester, wanted.Id, offered.Id);
        using var duplicate = await requester.PostAsJsonAsync("/api/exchanges",
            new CreateExchangeRequest(wanted.Id, offered.Id));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var approve = await owner.PostAsync($"/api/exchanges/{request.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        using var cancel = await requester.PostAsync($"/api/exchanges/{request.Id}/cancel", null);
        Assert.Equal(ExchangeRequestStatus.Cancelled,
            (await cancel.Content.ReadFromJsonAsync<ExchangeRequestResponse>())!.Status);
        var replacement = await CreateExchangeAsync(requester, wanted.Id, offered.Id);
        using var replacementApproval = await owner.PostAsync($"/api/exchanges/{replacement.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, replacementApproval.StatusCode);
    }

    [Fact]
    public async Task Notifications_ArePrivatePersistentAndMarkedReadByCategory()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, borrowerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var borrower = borrowerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        var request = await CreateBorrowAsync(borrower, listing.Id, start, start.AddDays(2));

        using var anonymous = await _guest.GetAsync("/api/notifications");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var ownerSnapshot = await owner.GetFromJsonAsync<NotificationSnapshot>("/api/notifications");
        var borrowerSnapshot = await borrower.GetFromJsonAsync<NotificationSnapshot>("/api/notifications");
        Assert.Equal(1, ownerSnapshot!.BorrowingUnread);
        Assert.Empty(borrowerSnapshot!.Items);
        var notification = Assert.Single(ownerSnapshot.Items);
        Assert.Contains("requested to borrow your", notification.Message);
        Assert.DoesNotContain('@', notification.Message);
        Assert.False(notification.Seen);

        using var anotherUserSeen = await borrower.PostAsJsonAsync("/api/notifications/seen",
            new MarkNotificationsSeenRequest([notification.Id]));
        Assert.Equal(HttpStatusCode.NoContent, anotherUserSeen.StatusCode);
        Assert.False(Assert.Single((await owner.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.Items).Seen);
        using var ownerSeen = await owner.PostAsJsonAsync("/api/notifications/seen",
            new MarkNotificationsSeenRequest([notification.Id]));
        Assert.Equal(HttpStatusCode.NoContent, ownerSeen.StatusCode);
        Assert.True(Assert.Single((await owner.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.Items).Seen);

        using var approved = await owner.PostAsync($"/api/borrowing/{request.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal(1, (await borrower.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.BorrowingUnread);
        using var otherUserRead = await owner.PostAsync("/api/notifications/read/Borrowing", null);
        Assert.Equal(HttpStatusCode.NoContent, otherUserRead.StatusCode);
        Assert.Equal(1, (await borrower.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.BorrowingUnread);
        using var read = await owner.PostAsync("/api/notifications/read/Borrowing", null);
        Assert.Equal(HttpStatusCode.NoContent, read.StatusCode);
        Assert.Equal(0, (await owner.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.BorrowingUnread);
    }

    [Fact]
    public async Task Messages_ArePrivateToParticipantsAndContinueAfterListingArchive()
    {
        var (_, ownerClient) = await SignInAsync();
        var (_, visitorClient) = await SignInAsync();
        var (_, strangerClient) = await SignInAsync();
        using var owner = ownerClient;
        using var visitor = visitorClient;
        using var stranger = strangerClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        using var anonymous = await _guest.GetAsync("/api/messages/threads");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var ownThread = await owner.PostAsJsonAsync("/api/messages/threads",
            new StartMessageThreadRequest(listing.Id));
        Assert.Equal(HttpStatusCode.BadRequest, ownThread.StatusCode);

        using var created = await visitor.PostAsJsonAsync("/api/messages/threads",
            new StartMessageThreadRequest(listing.Id));
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var thread = await created.Content.ReadFromJsonAsync<MessageThreadSummary>();
        Assert.NotNull(thread);
        Assert.Equal(listing.Id, thread.ListingId);
        using var repeat = await visitor.PostAsJsonAsync("/api/messages/threads",
            new StartMessageThreadRequest(listing.Id));
        Assert.Equal(thread.Id, (await repeat.Content.ReadFromJsonAsync<MessageThreadSummary>())!.Id);
        using var strangerRead = await stranger.GetAsync($"/api/messages/threads/{thread.Id}");
        using var strangerSend = await stranger.PostAsJsonAsync($"/api/messages/threads/{thread.Id}",
            new SendDirectMessageRequest("Not a participant"));
        Assert.Equal(HttpStatusCode.NotFound, strangerRead.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, strangerSend.StatusCode);

        using var sent = await visitor.PostAsJsonAsync($"/api/messages/threads/{thread.Id}",
            new SendDirectMessageRequest("  Is this item available?  "));
        Assert.Equal(HttpStatusCode.Created, sent.StatusCode);
        Assert.Equal("Is this item available?", (await sent.Content.ReadFromJsonAsync<DirectMessageResponse>())!.Body);
        var ownerPage = await owner.GetFromJsonAsync<DirectMessagePage>($"/api/messages/threads/{thread.Id}");
        Assert.Equal("Is this item available?", Assert.Single(ownerPage!.Items).Body);
        Assert.Equal(1, (await owner.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.MessagesUnread);
        var ownerThreads = await owner.GetFromJsonAsync<MessageThreadPage>("/api/messages/threads");
        Assert.Equal(thread.Id, Assert.Single(ownerThreads!.Items).Id);
        Assert.DoesNotContain('@', ownerThreads.Items[0].OtherMemberName);

        using var archive = await owner.DeleteAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        using var reply = await owner.PostAsJsonAsync($"/api/messages/threads/{thread.Id}",
            new SendDirectMessageRequest("Yes, let's arrange a pickup."));
        Assert.Equal(HttpStatusCode.Created, reply.StatusCode);
        Assert.Equal(1, (await visitor.GetFromJsonAsync<NotificationSnapshot>("/api/notifications"))!.MessagesUnread);
        using var newThreadAfterArchive = await stranger.PostAsJsonAsync("/api/messages/threads",
            new StartMessageThreadRequest(listing.Id));
        Assert.Equal(HttpStatusCode.NotFound, newThreadAfterArchive.StatusCode);
    }

    [Fact]
    public async Task Messages_RejectEmptyBodiesAndLimitHourlySending()
    {
        var (_, ownerClient) = await SignInAsync();
        var (visitorId, visitorClient) = await SignInAsync();
        using var owner = ownerClient;
        using var visitor = visitorClient;
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        using var created = await visitor.PostAsJsonAsync("/api/messages/threads",
            new StartMessageThreadRequest(listing.Id));
        var thread = (await created.Content.ReadFromJsonAsync<MessageThreadSummary>())!;
        using var empty = await visitor.PostAsJsonAsync($"/api/messages/threads/{thread.Id}",
            new SendDirectMessageRequest("   "));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        await using (var context = _database.CreateContext())
        {
            var now = DateTimeOffset.UtcNow;
            context.DirectMessages.AddRange(Enumerable.Range(0, 30).Select(_ => new DirectMessage
            {
                ThreadId = thread.Id, SenderId = visitorId, Body = "Previous message", CreatedAt = now
            }));
            await context.SaveChangesAsync();
        }
        using var limited = await visitor.PostAsJsonAsync($"/api/messages/threads/{thread.Id}",
            new SendDirectMessageRequest("One more"));
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    private HttpClient CreateClient() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    [Fact]
    public async Task Moderation_HidesCommunityRequestsFromGuestsAndOffers()
    {
        var (adminId, adminClient) = await SignInAsync();
        var (_, requesterClient) = await SignInAsync();
        var (_, offererClient) = await SignInAsync();
        using var admin = adminClient;
        using var requester = requesterClient;
        using var offerer = offererClient;
        using (var scope = _factory.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await manager.AddToRoleAsync((await manager.FindByIdAsync(adminId.ToString()))!, Roles.Admin)).Succeeded);
        }
        var categoryId = await CategoryAsync();
        using var created = await requester.PostAsJsonAsync("/api/community-requests", new CommunityRequestInput
        {
            CategoryId = categoryId, Title = "Need an office chair",
            Description = "A chair for a community meeting", City = "Colombo"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var need = (await created.Content.ReadFromJsonAsync<CommunityRequestResponse>())!;
        var listing = await CreateListingAsync(offerer, Request(categoryId, "Office chair"));
        using var forbidden = await requester.PutAsJsonAsync($"/api/moderation/community-requests/{need.Id}",
            new { restricted = true, reason = "Spam" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var hidden = await admin.PutAsJsonAsync($"/api/moderation/community-requests/{need.Id}",
            new { restricted = true, reason = "Review content" });
        Assert.Equal(HttpStatusCode.NoContent, hidden.StatusCode);
        var publicPage = await _guest.GetFromJsonAsync<CommunityRequestPage>("/api/community-requests");
        Assert.DoesNotContain(publicPage!.Items, item => item.Id == need.Id);
        var mine = await requester.GetFromJsonAsync<CommunityRequestPage>("/api/community-requests/mine");
        Assert.True(Assert.Single(mine!.Items, item => item.Id == need.Id).IsModerated);
        using var blockedOffer = await offerer.PostAsJsonAsync($"/api/community-requests/{need.Id}/offers",
            new CommunityOfferInput { ListingId = listing.Id, Message = "I can offer this chair." });
        Assert.Equal(HttpStatusCode.NotFound, blockedOffer.StatusCode);
        using var restored = await admin.PutAsJsonAsync($"/api/moderation/community-requests/{need.Id}",
            new { restricted = false, reason = "Review completed" });
        Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);
        publicPage = await _guest.GetFromJsonAsync<CommunityRequestPage>("/api/community-requests");
        Assert.Contains(publicPage!.Items, item => item.Id == need.Id);
    }

    [Fact]
    public async Task Moderation_HidesListingsAndRevokesSuspendedMemberSessions()
    {
        var (adminId, admin) = await SignInAsync();
        var (ownerId, owner) = await SignInAsync();
        using var adminClient = admin;
        using var ownerClient = owner;
        using (var scope = _factory.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await manager.AddToRoleAsync((await manager.FindByIdAsync(adminId.ToString()))!, Roles.Admin)).Succeeded);
        }
        var listing = await CreateListingAsync(owner, Request(await CategoryAsync()));
        using var anonymous = await _guest.GetAsync("/api/moderation/members");
        using var forbidden = await owner.GetAsync("/api/moderation/listings");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var invalid = await admin.PutAsJsonAsync($"/api/moderation/listings/{listing.Id}", new { restricted = true, reason = "" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var hidden = await admin.PutAsJsonAsync($"/api/moderation/listings/{listing.Id}", new { restricted = true, reason = "Policy review" });
        Assert.Equal(HttpStatusCode.NoContent, hidden.StatusCode);
        using var unavailable = await _guest.GetAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NotFound, unavailable.StatusCode);
        var mine = await owner.GetFromJsonAsync<ListingPage>($"{ListingsPath}/mine");
        Assert.True(Assert.Single(mine!.Items).IsModerated);
        using var edited = await owner.PutAsJsonAsync($"{ListingsPath}/{listing.Id}", Request(listing.CategoryId));
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        using var stillHidden = await _guest.GetAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.NotFound, stillHidden.StatusCode);
        using var restored = await admin.PutAsJsonAsync($"/api/moderation/listings/{listing.Id}", new { restricted = false, reason = "Review completed" });
        Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);
        using var visible = await _guest.GetAsync($"{ListingsPath}/{listing.Id}");
        Assert.Equal(HttpStatusCode.OK, visible.StatusCode);
        using var protectedAdmin = await admin.PutAsJsonAsync($"/api/moderation/members/{adminId}", new { restricted = true, reason = "Test protection" });
        Assert.Equal(HttpStatusCode.Conflict, protectedAdmin.StatusCode);
        using var suspended = await admin.PutAsJsonAsync($"/api/moderation/members/{ownerId}", new { restricted = true, reason = "Policy review" });
        Assert.Equal(HttpStatusCode.NoContent, suspended.StatusCode);
        using var rejectedSession = await owner.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, rejectedSession.StatusCode);
        using var reactivated = await admin.PutAsJsonAsync($"/api/moderation/members/{ownerId}", new { restricted = false, reason = "Review completed" });
        Assert.Equal(HttpStatusCode.NoContent, reactivated.StatusCode);
        using var oldSession = await owner.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, oldSession.StatusCode);
        await using var context = _database.CreateContext();
        Assert.Equal(4, await context.ModerationActions.CountAsync(action => action.ActorId == adminId));
    }

    private async Task<(Guid OwnerId, HttpClient Client)> SignInAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var id = Guid.NewGuid();
        var email = $"{id:N}@example.com";
        var user = new ApplicationUser
        {
            Id = id,
            Email = email,
            UserName = email,
            PhoneNumber = $"+1202{RandomNumberGenerator.GetInt32(1000000, 10000000)}",
            EmailConfirmed = true,
            PhoneNumberConfirmed = true,
            IsActive = true
        };
        _userIds.Add(id);
        Assert.True((await manager.CreateAsync(user, TestPassword)).Succeeded);
        Assert.True((await manager.AddToRoleAsync(user, Roles.User)).Succeeded);

        var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email, Password = TestPassword
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.True(!string.IsNullOrWhiteSpace(login?.AccessToken));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return (id, client);
    }

    private async Task<Guid> CategoryAsync(string name = "Tools & DIY")
    {
        var categories = await _guest.GetFromJsonAsync<CategoryResponse[]>("/api/categories");
        return Assert.Single(categories!, category => category.Name == name).Id;
    }

    private async Task<Guid> AddCategoryAsync(bool active)
    {
        await using var context = _database.CreateContext();
        var category = new ItemCategory { Name = $"Test category {Guid.NewGuid():N}", IsActive = active };
        _categoryIds.Add(category.Id);
        context.ItemCategories.Add(category);
        await context.SaveChangesAsync();
        return category.Id;
    }

    private static ListingRequest Request(Guid categoryId, string title = "Test item", ListingType type = ListingType.Borrow,
        string city = "Colombo", bool available = true) => new()
    {
        CategoryId = categoryId,
        Title = title,
        Description = "An item available for the local community.",
        Condition = ItemCondition.Good,
        ListingType = type,
        City = city,
        IsAvailable = available
    };

    private static async Task<ListingResponse> CreateListingAsync(HttpClient client, ListingRequest request)
    {
        using var response = await client.PostAsJsonAsync(ListingsPath, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var listing = await response.Content.ReadFromJsonAsync<ListingResponse>();
        Assert.NotNull(listing);
        return listing;
    }

    private static async Task<BorrowRequestResponse> CreateBorrowAsync(HttpClient client, Guid listingId,
        DateOnly startDate, DateOnly endDate)
    {
        using var response = await client.PostAsJsonAsync("/api/borrowing", new CreateBorrowRequest
        {
            ListingId = listingId, StartDate = startDate, EndDate = endDate
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BorrowRequestResponse>())!;
    }

    private static async Task<DonationRequestResponse> CreateDonationAsync(HttpClient client, Guid listingId)
    {
        using var response = await client.PostAsJsonAsync("/api/donations", new { listingId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DonationRequestResponse>())!;
    }

    private static async Task<ExchangeRequestResponse> CreateExchangeAsync(HttpClient client,
        Guid requestedListingId, Guid offeredListingId)
    {
        using var response = await client.PostAsJsonAsync("/api/exchanges",
            new CreateExchangeRequest(requestedListingId, offeredListingId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ExchangeRequestResponse>())!;
    }

    private static async Task<HttpResponseMessage> UploadPhotoAsync(HttpClient client, string path, byte[] bytes)
    {
        using var body = new MultipartFormDataContent();
        var photo = new ByteArrayContent(bytes);
        photo.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        body.Add(photo, "photo", "photo.png");
        return await client.PutAsync(path, body);
    }

    private static byte[] PngWithMetadata()
    {
        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), 1);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4, 4), 1);
        header[8] = 8;
        header[9] = 6;
        WriteChunk(output, "IHDR", header);
        WriteChunk(output, "tEXt", Encoding.ASCII.GetBytes("Comment\0private-location"));

        using var compressed = new MemoryStream();
        using (var zip = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zip.Write([0, 255, 0, 0, 255]);
        }
        WriteChunk(output, "IDAT", compressed.ToArray());
        WriteChunk(output, "IEND", []);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, string name, byte[] data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        output.Write(length);
        var type = Encoding.ASCII.GetBytes(name);
        output.Write(type);
        output.Write(data);

        var crc = uint.MaxValue;
        foreach (var value in type.Concat(data))
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 1 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
            }
        }
        BinaryPrimitives.WriteUInt32BigEndian(length, ~crc);
        output.Write(length);
    }
}
