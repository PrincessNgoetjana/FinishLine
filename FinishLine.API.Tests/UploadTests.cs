using System.Net;
using FinishLine.API.Dtos;
using FinishLine.API.Services;
using Xunit;

namespace FinishLine.API.Tests;

/// <summary>Event banner and profile picture uploads to (fake) Azure Blob Storage.</summary>
public class UploadTests : ApiTestBase
{
    private static byte[] TooLargePng()
    {
        var bytes = new byte[ImageUploadRules.MaxBytes + 1];
        PngBytes.CopyTo(bytes, 0);
        return bytes;
    }

    // ---------- Event banners ----------

    [Fact]
    public async Task UploadBanner_AsOwner_Returns200_StoresBlob_AndSavesUrl()
    {
        await LoginAsync(Thabo); // owns event 1

        var response = await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ev = await ReadAsync<EventResponse>(response);
        Assert.StartsWith(FakeBlobStorageService.BaseUrl, ev.BannerImageUrl);
        Assert.Single(Factory.Blobs.Blobs);
        Assert.Equal("image/png", Factory.Blobs.Blobs.Values.Single().ContentType);
        Assert.Equal(ev.BannerImageUrl, UseDb(db => db.Events.Single(e => e.EventID == 1).BannerImageUrl));
    }

    [Fact]
    public async Task UploadBanner_Again_ReplacesAndDeletesOldBlob()
    {
        await LoginAsync(Thabo);
        var first = await ReadAsync<EventResponse>(await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes)));

        var second = await ReadAsync<EventResponse>(await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes, "new.png")));

        Assert.NotEqual(first.BannerImageUrl, second.BannerImageUrl);
        Assert.Contains(first.BannerImageUrl!, Factory.Blobs.DeletedUrls);
        Assert.Single(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadBanner_ThenGetImage_ReturnsTheImage()
    {
        await LoginAsync(Thabo);
        var ev = await ReadAsync<EventResponse>(await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes)));
        var blobName = BlobStorageService.GetBlobName(ev.BannerImageUrl);

        var image = await Client.GetAsync($"/api/images/{blobName}");

        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await image.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("notes.txt", "text/plain")]
    [InlineData("banner.gif", "image/gif")]
    [InlineData("banner.png", "application/pdf")]
    public async Task UploadBanner_WithWrongFileType_Returns400_AndStoresNothing(string fileName, string contentType)
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes, fileName, contentType));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadBanner_WithRenamedNonImageFile_Returns400()
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsync("/api/events/1/banner", FileForm("not an image"u8.ToArray(), "fake.png"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadBanner_LargerThan5MB_Returns400_AndStoresNothing()
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsync("/api/events/1/banner", FileForm(TooLargePng()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadBanner_WithoutFile_Returns400()
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsync("/api/events/1/banner", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadBanner_ForAnotherOrganisersEvent_Returns403_AndChangesNothing()
    {
        await LoginAsync(Lindiwe); // event 1 belongs to Thabo

        var response = await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
        Assert.Null(UseDb(db => db.Events.Single(e => e.EventID == 1).BannerImageUrl));
    }

    [Fact]
    public async Task UploadBanner_AsParticipant_Returns403()
    {
        await LoginAsync(Sipho);

        var response = await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UploadBanner_Anonymous_Returns401()
    {
        var response = await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadBanner_ForUnknownEvent_Returns404()
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsync("/api/events/9999/banner", FileForm(PngBytes));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteEvent_WithBanner_AlsoDeletesTheBlob()
    {
        await LoginAsync(Thabo);
        var ev = await ReadAsync<EventResponse>(await Client.PostAsync("/api/events/1/banner", FileForm(PngBytes)));

        var response = await Client.DeleteAsync("/api/events/1");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(ev.BannerImageUrl!, Factory.Blobs.DeletedUrls);
    }

    // ---------- Profile pictures ----------

    [Theory]
    [InlineData(Sipho)]
    [InlineData(Thabo)]
    public async Task UploadPicture_AsAnyLoggedInUser_Returns200_AndSavesUrl(string email)
    {
        await LoginAsync(email);

        var response = await Client.PostAsync("/api/users/me/picture", FileForm(PngBytes, "me.png"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await ReadAsync<ProfileResponse>(response);
        Assert.StartsWith(FakeBlobStorageService.BaseUrl, profile.ProfilePictureUrl);

        var me = await ReadAsync<ProfileResponse>(await Client.GetAsync("/api/users/me"));
        Assert.Equal(profile.ProfilePictureUrl, me.ProfilePictureUrl);
    }

    [Fact]
    public async Task UploadPicture_Again_DeletesOldBlob()
    {
        await LoginAsync(Amahle);
        var first = await ReadAsync<ProfileResponse>(await Client.PostAsync("/api/users/me/picture", FileForm(PngBytes)));

        await Client.PostAsync("/api/users/me/picture", FileForm(PngBytes));

        Assert.Contains(first.ProfilePictureUrl!, Factory.Blobs.DeletedUrls);
        Assert.Single(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadPicture_WithWrongFileType_Returns400()
    {
        await LoginAsync(Sipho);

        var response = await Client.PostAsync("/api/users/me/picture", FileForm(PngBytes, "me.bmp", "image/bmp"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadPicture_LargerThan5MB_Returns400()
    {
        await LoginAsync(Sipho);

        var response = await Client.PostAsync("/api/users/me/picture", FileForm(TooLargePng()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task UploadPicture_Anonymous_Returns401()
    {
        var response = await Client.PostAsync("/api/users/me/picture", FileForm(PngBytes));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(Factory.Blobs.Blobs);
    }

    [Fact]
    public async Task GetImage_WithUnknownName_Returns404()
    {
        var response = await Client.GetAsync("/api/images/banner-doesnotexist.png");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
