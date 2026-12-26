namespace CloudManager.Host.Components.Pages;

using CloudManager.Host.Components.Dialogs;
using CloudManager.Host.Infrastructure.Components;

using Microsoft.AspNetCore.Components;

using MudBlazor;

public sealed partial class EcrImagesPage
{
    [Inject]
    public required EcrService Service { get; set; }

    [Parameter]
    public string Repository { get; set; } = string.Empty;

    private List<EcrImageInfo> images = [];

    private string? lifecyclePolicy;

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task LoadAsync() =>
        LoadAsync(async () =>
        {
            images = await Service.ListImagesAsync(Repository, CancellationToken);
            lifecyclePolicy = await Service.GetLifecyclePolicyAsync(Repository, CancellationToken);
        });

    internal static string GetDeleteMessage(EcrImageInfo image)
    {
        var name = image.Tags.Count > 0 ? String.Join(", ", image.Tags) : image.Tag ?? image.Digest;
        return $"イメージ「{name}」を削除します。";
    }

    private async Task DeleteAsync(EcrImageInfo image)
    {
        var shortDigest = image.Digest.Length > 19 ? image.Digest[^7..] : image.Digest;
        var dialogParams = new DialogParameters<ConfirmDialog>
        {
            { x => x.Title, "イメージ削除確認" },
            { x => x.Message, GetDeleteMessage(image) },
            { x => x.RequireConfirmText, shortDigest }
        };
        var dialog = await DialogService.ShowAsync<ConfirmDialog>("削除確認", dialogParams);
        var result = await dialog.Result;
        if (result is null || result.Canceled)
        {
            return;
        }

        await RunAsync("実行中...", async (_, cancellationToken) =>
        {
            await Service.DeleteImageAsync(Repository, image.Digest, cancellationToken);
            Snackbar.AddSuccess($"{image.Tag ?? image.Digest} を削除しました。");
            await LoadAsync();
        });
    }
}
