namespace CloudManager.Components;

using Bunit;

using CloudManager.Host.Components.Dialogs;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using MudBlazor;

public sealed class SsmParameterEditTests : MudBlazorTestBase
{
    [Theory]
    [InlineData("String")]
    [InlineData("SecureString")]
    [InlineData("StringList")]
    public async Task AdditionDoesNotRequestOverwrite(string type)
    {
        var result = await SubmitAsync(type, false, null).ConfigureAwait(true);
        Assert.False(result.Overwrite);
        Assert.Equal("existing", result.Name);
        Assert.Equal("updated", result.Value);
        Assert.Equal(type, result.Type);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EditingKeepsOverwriteChoice(bool overwrite)
    {
        var result = await SubmitAsync("SecureString", true, overwrite).ConfigureAwait(true);
        Assert.Equal(overwrite, result.Overwrite);
    }

    private async Task<SsmParameterEditParams> SubmitAsync(string type, bool edit, bool? overwrite)
    {
        var provider = Render<MudDialogProvider>();
        var service = Services.GetRequiredService<IDialogService>();
        IDialogReference? dialog = null;
        await provider.InvokeAsync(async () =>
        {
            dialog = await service.ShowAsync<SsmParameterEditDialog>("test", new DialogParameters
            {
                [nameof(SsmParameterEditDialog.IsEdit)] = edit,
                [nameof(SsmParameterEditDialog.InitialName)] = "existing",
                [nameof(SsmParameterEditDialog.InitialValue)] = "updated",
                [nameof(SsmParameterEditDialog.InitialType)] = type
            }).ConfigureAwait(true);
        }).ConfigureAwait(true);
        await provider.WaitForAssertionAsync(() => Assert.Contains("保存", provider.Markup, StringComparison.Ordinal)).ConfigureAwait(true);
        if (overwrite is not null)
        {
            await provider.Find("input[type=checkbox]").ChangeAsync(new ChangeEventArgs { Value = overwrite.Value }).ConfigureAwait(true);
        }
        await provider.FindAll("button").Single(button => button.TextContent.Contains("保存", StringComparison.Ordinal)).ClickAsync(new MouseEventArgs()).ConfigureAwait(true);
        Assert.NotNull(dialog);
        var result = await dialog.Result.ConfigureAwait(true);
        Assert.NotNull(result);
        return Assert.IsType<SsmParameterEditParams>(result.Data);
    }
}
