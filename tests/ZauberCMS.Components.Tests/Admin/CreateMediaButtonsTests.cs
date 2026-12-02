using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.MediaSection.Buttons;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Tests.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using MediaItem = ZauberCMS.Core.Media.Models.Media;
using MediaType = ZauberCMS.Core.Media.Models.MediaType;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-1264: the folder page's Create folder ▾ acted on the folder before when pressed while the next folder loaded, and
/// a late answer for a folder left behind (a quick Back) made every later Create folder or Upload write into that one.
/// </summary>
public class CreateMediaButtonsTests
{
    private sealed class Library
    {
        public readonly MediaItem A = new() { Name = "Hackney", MediaType = MediaType.Folder };
        public readonly MediaItem B = new() { Name = "Projects", MediaType = MediaType.Folder };
        public TaskCompletionSource HoldB { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>B's answer has been handed back (its caller's continuation is queued on the renderer).</summary>
        public volatile bool BAnswered;

        public async Task<MediaItem?> GetAsync(GetMediaParameters parameters)
        {
            if (parameters.Id == B.Id)
            {
                await HoldB.Task;
                BAnswered = true;
                return B;
            }

            return parameters.Id == A.Id ? A : null;
        }
    }

    private static (AdminTestContext Context, Library Library, MediaPickerPropertyVisualStateTests.RecordingPanels Panels) Context()
    {
        var library = new Library();
        var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name == nameof(IMediaService.GetMediaAsync)
            ? library.GetAsync((GetMediaParameters)args![0]!)
            : throw new InvalidOperationException($"{method.Name} was not expected")));
        return (context, library, new MediaPickerPropertyVisualStateTests.RecordingPanels());
    }

    private static Guid? PanelFolder(MediaPickerPropertyVisualStateTests.RecordingPanels panels) =>
        panels.Opened.Single().Parameters.Get<Guid>(nameof(CreateMediaFolderPanel.ParentId));

    [Fact]
    public async Task ZA1264_create_folder_pressed_while_the_next_folder_loads_is_for_that_folder()
    {
        var (context, library, panels) = Context();
        using var _ = context;
        var cut = context.Render<CreateMediaButtons>(p => p.AddCascadingValue(panels.Service).Add(c => c.ParentId, (Guid?)library.A.Id));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".rz-splitbutton")));

        // The page moves to B; its folder is still loading when Create folder is pressed
        cut.Render(p => p.Add(c => c.ParentId, (Guid?)library.B.Id));
        var press = cut.InvokeAsync(() => cut.Find(".rz-splitbutton > button").Click());
        library.HoldB.SetResult();
        await press;

        cut.WaitForAssertion(() => Assert.Equal(library.B.Id, PanelFolder(panels)));
    }

    [Fact]
    public async Task ZA1264_a_late_answer_for_a_folder_left_behind_is_dropped()
    {
        var (context, library, panels) = Context();
        using var _ = context;
        var cut = context.Render<CreateMediaButtons>(p => p.AddCascadingValue(panels.Service).Add(c => c.ParentId, (Guid?)library.A.Id));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".rz-splitbutton")));

        // B asked for (held), then back to A, which answers at once; then B's answer arrives
        cut.Render(p => p.Add(c => c.ParentId, (Guid?)library.B.Id));
        cut.Render(p => p.Add(c => c.ParentId, (Guid?)library.A.Id));
        library.HoldB.SetResult();
        cut.WaitForAssertion(() => Assert.True(library.BAnswered));
        // The late answer's continuation runs on the renderer before this
        await cut.InvokeAsync(() => { });

        await cut.InvokeAsync(() => cut.Find(".rz-splitbutton > button").Click());
        cut.WaitForAssertion(() => Assert.Equal(library.A.Id, PanelFolder(panels)));
    }
}
