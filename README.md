# FocusFlow: Discord-style call view + camera, and the user profile card

Two changes in one drop. Both are on top of `main` at `bd3b687`.

Changed files (drop them over the repo root, nothing else):

    # call view (no C#)
    FocusFlow.PL/wwwroot/js/community/voice.js
    FocusFlow.PL/wwwroot/css/voice-controls.css

    # profile card
    FocusFlow.BLL/DTOs/Accounts/ProfileDto.cs
    FocusFlow.BLL/DTOs/Accounts/UpdateProfileRequest.cs
    FocusFlow.BLL/DTOs/Accounts/PublicProfileDto.cs            (new)
    FocusFlow.BLL/DTOs/Accounts/SaveProfileNoteRequest.cs      (new)
    FocusFlow.BLL/Mappers/ApiUrls.cs
    FocusFlow.BLL/Mappers/ProfileMapper.cs
    FocusFlow.BLL/Services/Abstractions/Accounts/IProfileService.cs
    FocusFlow.BLL/Services/Abstractions/Platform/IFileStorage.cs
    FocusFlow.BLL/Services/Implementations/Accounts/ProfileService.cs
    FocusFlow.BLL/Services/Implementations/Platform/FileStorage.cs
    FocusFlow.DAL/Entities/Accounts/User.cs
    FocusFlow.DAL/Entities/Community/UserNote.cs               (new)
    FocusFlow.DAL/Extensions/DataAccessExtensions.cs
    FocusFlow.DAL/Persistence/Configurations/Accounts/UserConfiguration.cs
    FocusFlow.DAL/Persistence/Configurations/Community/UserNoteConfiguration.cs (new)
    FocusFlow.DAL/Persistence/FocusFlowDbContext.cs
    FocusFlow.DAL/UnitOfWorks/Abstractions/IUnitOfWork.cs
    FocusFlow.DAL/UnitOfWorks/Implementations/UnitOfWork.cs
    FocusFlow.DAL/Migrations/20261219133820_AddProfileCardFields.cs            (new)
    FocusFlow.DAL/Migrations/20261219133820_AddProfileCardFields.Designer.cs   (new)
    FocusFlow.DAL/Migrations/FocusFlowDbContextModelSnapshot.cs
    FocusFlow.PL/Controllers/Accounts/ProfileController.cs
    FocusFlow.PL/Localization/ServerMessages.cs
    FocusFlow.PL/Pages/App/Profile.cshtml
    FocusFlow.PL/Pages/App/UserProfile.cshtml                   (new)
    FocusFlow.PL/wwwroot/js/profile.js
    FocusFlow.PL/wwwroot/js/user-profile.js                     (new)
    FocusFlow.PL/wwwroot/js/community/members.js
    FocusFlow.PL/wwwroot/css/profile-card.css                   (new)

    # one shared file, both changes' labels live here
    FocusFlow.PL/Resources/SharedResource.resx
    FocusFlow.PL/Resources/SharedResource.ar.resx

The two resx files carry both sets of labels: the 14 `Voice.*` keys for the call
view and the 43 profile keys (`Profile.*`, `PublicProfile.*`, `Members.ViewProfile`).
Nothing was dropped from either side.

## Apply

From the repo root, either unzip this file over it:

    unzip -o FocusFlow-CallView-And-Profile.zip

or apply the patch:

    git apply FocusFlow-CallView-And-Profile.patch

Then the one database step (the profile card adds two columns and one table;
the call view adds nothing):

    dotnet ef database update --project FocusFlow.DAL --startup-project FocusFlow.PL

Then run it as usual:

    dotnet run --project FocusFlow.PL

Do not skip the `database update`: the profile page and the new /u/{id} page read
`Users.Bio`, `Users.CoverImage` and the `UserNotes` table, and will error without them.

## Test in one minute

Call view:

1. Open /teams, click a voice channel (the 🔊 one). The main area becomes the call grid.
2. Press the camera button in the bottom bar (or "Turn on camera" on your own tile) and allow the browser.
3. Join the same channel from a second window or your phone on the same network, camera on in both:
   you see each other's video, a green ring on whoever is talking, and the mic/camera badges.
4. "Chat" in the call header goes back to messages; clicking the channel name in the sidebar dock brings the call back.

Profile card:

5. Open Profile, pick a cover and write a bio, Save, then click "View profile" and open the
   same /u/{id} from a second account to see Message, the friend request and the private note.

## What is in the call view

- The call takes over the middle column: equal 16:9 tiles, centred, 2/3/4 columns by head count (Discord's table),
  the last row centred, your own camera mirrored, coloured placeholder with initials when a camera is off.
- Bottom bar: mic, deafen (silences everyone and mutes you), camera, screen share, leave.
- Sidebar keeps the Discord-style "Voice connected" panel: channel name, people count, state chips, four quick buttons.
- Camera is asked for only when you press the camera button, never on page load, never before you join.
- Screen shares land in the same grid as a tile with a "Watch Stream" button that opens fullscreen.
- Screen share and camera tracks are signalled between peers, so turning one off removes the tile on the other side.
- Mobile: the mini bar gains camera and open-call buttons.

## What is in the profile card

- /u/{userId} for every user: cover banner, round avatar with a presence dot, display name and
  @nickname, badges (Admin / Verified), Message and friend buttons, Bio, Member since, Connections
  (the Google / LinkedIn sign-ins that user actually linked) and a note only the viewer can see.
- No cover means a gradient derived from the user id, like Discord's default banners.
- /profile opens with a cover + avatar header (Change cover, Change picture, View profile) and a
  Bio field with a 190-character counter, saved with the existing Save changes button.
- The team member popover (Community > Members) has a "View profile" button.
- Friendships and DMs are reused, not reinvented: Message opens /friends?dm=<id>, and Add friend /
  Accept / Decline / Cancel / Remove call the existing /api/friends/* routes.
- The card uses the app's own colour tokens, so it matches the light theme and the dark theme.
