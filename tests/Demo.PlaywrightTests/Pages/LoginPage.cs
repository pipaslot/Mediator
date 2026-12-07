namespace Demo.PlaywrightTests.Pages;

internal static class Users
{
    public const string Customer = "alice";
    public const string OtherCustomer = "carol";
    public const string Agent = "bob";
}

internal class LoginPage(IPage page)
{
    /// <summary>Signs in and waits for the interactive list of tickets</summary>
    public async Task SignIn(string user)
    {
        await page.GotoAsync("Account/Login");
        await page.Locator($"button[value={user}]").ClickAsync();
        await page.WaitForURLAsync(url => !url.Contains("/Account/"));
        await page.WaitForInteractive();
    }

    /// <summary>Signs out and waits for the redirect to the sign in page</summary>
    public async Task SignOut()
    {
        await page.GotoAsync("Account/Logout");
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("/Account/Login"));
    }
}
