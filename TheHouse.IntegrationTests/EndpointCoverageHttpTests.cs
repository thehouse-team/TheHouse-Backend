using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SkiaSharp;
using TheHouse.Application.Common;
using TheHouse.Domain.Entities;
using static TheHouse.IntegrationTests.UserResourceFactory;

namespace TheHouse.IntegrationTests;

// NV-28 T01–T03 (M-BE-100): casos por endpoint que faltaban según la medición
// del 2026-12-01. Cada ruta tiene en su propia URL un caso exitoso y uno
// negativo de seguridad. Los códigos son los del contrato vigente; estas
// pruebas no cambian la API.
public sealed class EndpointCoverageHttpTests
{
    private const string Landlord = "/api/v1/landlord";
    private const string Admin = "/api/v1/admin";
    private const string Some = "6a0000000000000000000001";

    // --- T01: rutas de staff ------------------------------------------

    public static TheoryData<string, string> StaffRoutes => new()
    {
        { "GET", $"{Admin}/audit/verify" },
        { "GET", $"{Admin}/buildings/{Some}" },
        { "POST", $"{Admin}/buildings/{Some}/reject" },
        { "POST", $"{Admin}/buildings/{Some}/unsuspend" },
        { "POST", $"{Admin}/reviews/{Some}/unhide" },
        { "POST", $"{Admin}/users/{Some}/unsuspend" },
    };

    [Theory]
    [MemberData(nameof(StaffRoutes))]
    public async Task Staff_routes_reject_anonymous_users_without_role_and_staff_without_mfa(string method, string path)
    {
        using var factory = new UserResourceFactory(requireStaffMfa: true);
        await factory.Moderation.GrantAsync(BobId, StaffRoles.Admin, "test", DateTimeOffset.UtcNow, CancellationToken.None);
        using var anonymous = factory.CreateHttpsClient();
        using var carol = await factory.ClientForAsync(CarolId);
        using var bob = await factory.ClientForAsync(BobId);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(anonymous, method, path, new { reason = "Prueba." })).StatusCode);
        await AssertCodeAsync(await SendAsync(carol, method, path, new { reason = "Prueba." }), HttpStatusCode.Forbidden, "role_required");
        await AssertCodeAsync(await SendAsync(bob, method, path, new { reason = "Prueba." }), HttpStatusCode.Forbidden, "mfa_required");
    }

    // --- T02: rutas del usuario y de sus recursos ----------------------

    public static TheoryData<string, string> UserRoutes => new()
    {
        { "POST", $"/api/v1/conversations/{Some}/read" },
        { "POST", $"{Landlord}/agreements/{Some}/code" },
        { "GET", $"{Landlord}/buildings/{Some}/publication" },
        { "GET", $"{Landlord}/buildings/{Some}/verification" },
        { "POST", $"{Landlord}/rooms/{Some}/copy-from" },
        { "POST", $"{Landlord}/rooms/{Some}/duplicate" },
        { "DELETE", $"{Landlord}/rooms/{Some}/photos/{Some}" },
        { "POST", $"{Landlord}/rooms/{Some}/resume" },
        { "GET", $"/api/v1/rooms/{Some}/reviews/eligibility" },
        { "GET", $"{Landlord}/agreements" },
        { "GET", $"{Landlord}/requests" },
        { "DELETE", $"/api/v1/smart-match/dismissals/{Some}" },
        { "DELETE", $"/api/v1/users/me/favorites/{Some}" },
        { "GET", "/api/v1/users/me/mfa" },
        { "GET", "/api/v1/users/me/reviews" },
        { "DELETE", "/api/v1/users/me/roommate-profile" },
    };

    [Theory]
    [MemberData(nameof(UserRoutes))]
    public async Task User_routes_require_a_session(string method, string path)
    {
        using var factory = new UserResourceFactory();
        using var anonymous = factory.CreateHttpsClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(anonymous, method, path, null)).StatusCode);
    }

    [Fact]
    public async Task Resources_of_another_user_are_not_found()
    {
        using var factory = new UserResourceFactory();
        var (alice, buildingId, roomId) = await DraftBuildingOfAliceAsync(factory);
        using var _ = alice;
        using var carol = await LandlordAsync(factory, CarolId, "Carla Ruiz", "+527731234568");
        using var bob = await factory.ClientForAsync(BobId);

        using (var added = await alice.PostAsync($"{Landlord}/rooms/{roomId}/photos", File(Png(640, 480), "cuarto.png")))
        {
            Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        }

        var photoId = factory.Media.Photos.Values.Single(photo => photo.RoomId == roomId).Id;
        var version = factory.Rooms.Rooms[roomId].Version;
        var now = DateTimeOffset.UtcNow;
        factory.Conversations.Conversations["6a00000000000000000000c1"] = new Conversation
        {
            Id = "6a00000000000000000000c1", RequestId = "6a00000000000000000000d1", RoomId = roomId,
            StudentId = BobId, OwnerId = AliceId, LastMessageAt = now, CreatedAt = now,
        };
        factory.Agreements.Agreements["6a00000000000000000000a1"] = new Agreement
        {
            Id = "6a00000000000000000000a1", RequestId = "6a00000000000000000000d1", RoomId = roomId, BuildingId = buildingId,
            OwnerId = AliceId, StudentId = BobId, ConversationId = "6a00000000000000000000c1", CreatedAt = now, UpdatedAt = now,
        };

        // Carol es arrendadora, pero ninguno de estos recursos es suyo: 404 sin revelar que existen.
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"{Landlord}/buildings/{buildingId}/publication")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"{Landlord}/buildings/{buildingId}/verification")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync($"{Landlord}/rooms/{roomId}/copy-from", new { sourceRoomId = roomId, version })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsync($"{Landlord}/rooms/{roomId}/duplicate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.DeleteAsync($"{Landlord}/rooms/{roomId}/photos/{photoId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsync($"{Landlord}/rooms/{roomId}/resume", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsync($"{Landlord}/agreements/6a00000000000000000000a1/code", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync("/api/v1/conversations/6a00000000000000000000c1/read", new { lastMessageId = Some })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/v1/rooms/{Some}/reviews/eligibility")).StatusCode);

        // Nada cambió: la foto sigue y el cuarto conserva su versión.
        Assert.True(factory.Media.Photos.ContainsKey(photoId));
        Assert.Equal(version, factory.Rooms.Rooms[roomId].Version);
    }

    [Fact]
    public async Task Landlord_lists_require_a_landlord_profile()
    {
        using var factory = new UserResourceFactory();
        using var bob = await factory.ClientForAsync(BobId);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.GetAsync($"{Landlord}/agreements")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.GetAsync($"{Landlord}/requests")).StatusCode);
    }

    // --- T03: caminos exitosos -----------------------------------------

    [Fact]
    public async Task Owner_reads_the_building_lists_its_rooms_and_removes_its_photo()
    {
        using var factory = new UserResourceFactory();
        var (alice, buildingId, roomId) = await DraftBuildingOfAliceAsync(factory);
        using var _ = alice;

        using (var building = await alice.GetAsync($"{Landlord}/buildings/{buildingId}"))
        {
            Assert.Equal(HttpStatusCode.OK, building.StatusCode);
            using var document = JsonDocument.Parse(await building.Content.ReadAsStringAsync());
            Assert.Equal(buildingId, document.RootElement.GetProperty("id").GetString());
            Assert.Equal(factory.Buildings.Buildings[buildingId].Version, document.RootElement.GetProperty("version").GetInt64());
        }

        using (var rooms = await alice.GetAsync($"{Landlord}/buildings/{buildingId}/rooms"))
        {
            Assert.Equal(HttpStatusCode.OK, rooms.StatusCode);
            using var document = JsonDocument.Parse(await rooms.Content.ReadAsStringAsync());
            var item = Assert.Single(document.RootElement.GetProperty("items").EnumerateArray());
            Assert.Equal(roomId, item.GetProperty("id").GetString());
        }

        Assert.Equal(HttpStatusCode.OK, (await alice.PutAsync($"{Landlord}/buildings/{buildingId}/photo", File(Png(1200, 900), "fachada.png"))).StatusCode);
        Assert.Single(factory.Media.Photos.Values, photo => photo.BuildingId == buildingId && photo.RoomId is null);
        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"{Landlord}/buildings/{buildingId}/photo")).StatusCode);
        Assert.DoesNotContain(factory.Media.Photos.Values, photo => photo.BuildingId == buildingId && photo.RoomId is null);
    }

    [Fact]
    public async Task Admin_suspends_a_user_and_the_session_stops_working()
    {
        using var factory = new UserResourceFactory();
        await factory.Moderation.GrantAsync(BobId, StaffRoles.Admin, "test", DateTimeOffset.UtcNow, CancellationToken.None);
        using var bob = await factory.ClientForAsync(BobId);
        using var alice = await factory.ClientForAsync(AliceId);
        Assert.Equal(HttpStatusCode.OK, (await alice.GetAsync("/api/v1/users/me")).StatusCode);

        using var suspended = await bob.PostAsJsonAsync($"{Admin}/users/{AliceId}/suspend", new { reason = "Prueba de suspensión." });
        Assert.Equal(HttpStatusCode.OK, suspended.StatusCode);
        Assert.True(factory.Moderation.Suspensions.ContainsKey(AliceId));
        Assert.Contains(factory.Moderation.Audit, item => item.Action == "user.suspended" && item.TargetId == AliceId);
        Assert.Equal(HttpStatusCode.Unauthorized, (await alice.GetAsync("/api/v1/users/me")).StatusCode);
    }

    [Fact]
    public async Task Student_reads_the_own_roommate_profile()
    {
        using var factory = new UserResourceFactory();
        var uttt = factory.Universities.Universities.Single(university => university.Code == "UTTT").Id;
        factory.Profiles.Profiles[AliceId] = new UserProfile { UserId = AliceId, Name = "Alice Martínez", UniversityId = uttt };
        using var alice = await factory.ClientForAsync(AliceId);
        Assert.Equal(HttpStatusCode.Created, (await alice.PutAsJsonAsync("/api/v1/users/me/roommate-profile", RoommateBody())).StatusCode);

        using var mine = await alice.GetAsync("/api/v1/users/me/roommate-profile");
        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        using var document = JsonDocument.Parse(await mine.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.GetProperty("visible").GetBoolean());
        Assert.Equal("walking", document.RootElement.GetProperty("zone").GetString());
    }

    // --- Apoyo ----------------------------------------------------------

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path, object? body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body is not null && method != "GET")
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpClient> LandlordAsync(UserResourceFactory factory, string userId, string name, string phone)
    {
        var client = await factory.ClientForAsync(userId);
        using var profile = await client.PostAsJsonAsync($"{Landlord}/profile", new { fullName = name, phone, rentalMode = "individual", acceptedTermsVersion = "2026-11" });
        Assert.True(profile.IsSuccessStatusCode, $"perfil de arrendador: {(int)profile.StatusCode}");
        return client;
    }

    private static async Task<(HttpClient Alice, string BuildingId, string RoomId)> DraftBuildingOfAliceAsync(UserResourceFactory factory)
    {
        var alice = await LandlordAsync(factory, AliceId, "Ana Arrendadora", "+527731234567");
        using var created = await alice.PostAsJsonAsync($"{Landlord}/buildings", new
        {
            type = "rooms_building",
            name = "Casa Estudiantes",
            address = new { street = "Calle 1", number = "1", neighborhood = "Centro", city = "Tula de Allende", state = "Hidalgo", postalCode = "42800" },
            location = new { lat = 20.0150, lng = -99.3420 },
            nearestUniversityId = factory.Universities.Universities.Single(university => university.Code == "UTTT").Id,
            allowedTenants = "any",
            services = new[] { "wifi" },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var buildingId = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetString()!;
        (await alice.PostAsJsonAsync($"{Landlord}/buildings/{buildingId}/rooms/generate", new
        {
            floors = 1,
            roomsPerFloor = new[] { 1 },
            @base = new { price = 2800, sizeM2 = 12m, type = "single", bathroom = "shared", availableFrom = "2026-12-01", minContract = "six_months" },
        })).Dispose();
        return (alice, buildingId, factory.Rooms.Rooms.Values.Single(room => room.BuildingId == buildingId).Id);
    }

    private static object RoommateBody() =>
        new
        {
            visible = true,
            budgetMin = 1500,
            budgetMax = 2500,
            zone = "walking",
            moveIn = DateTime.UtcNow.AddMonths(2).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
            durationMonths = 4,
            hasPlace = false,
            habits = new { schedule = "night", cleaning = "weekly", noise = "quiet", smoking = "no", pets = "none", social = "occasional" },
            about = "Estudio Software, soy ordenado.",
        };

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(new SKColor(30, 120, 200));
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static MultipartFormDataContent File(byte[] content, string name)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", name);
        return form;
    }

    private static async Task AssertCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        using var _ = response;
        Assert.Equal(status, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, document.RootElement.GetProperty("code").GetString());
    }
}
