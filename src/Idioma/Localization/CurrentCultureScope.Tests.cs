using CodeChops.Idioma.Tests.GeneratedSets;
using CodeChops.Idioma.Tests.TestHelpers;

namespace CodeChops.Idioma.Tests;

/// <summary>
/// <see cref="LocalizationRegistry.UseCurrentCulture"/> through the generated texts of <see cref="GeneratedLocalization"/>.
/// </summary>
public sealed class CurrentCultureScopeTests
{
    private static CultureInfo Dutch { get; } = CultureInfo.GetCultureInfo("nl-NL");

    [Test]
    public void UseCurrentCulture_ShouldGiveEveryKindOfTextItsWordingAndFormatValuesForTheCulture()
    {
        // Arrange
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");
        var before = GeneratedLocalization.Total(1234.5m);

        // Act
        string total, checkout, orders;

        using (LocalizationRegistry.UseCurrentCulture(Dutch))
        {
            total = GeneratedLocalization.Total(1234.5m);
            checkout = GeneratedLocalization.Checkout;
            orders = InlineTexts.Orders;
        }

        // Assert: Dutch inside the scope, and as before after it.
        before.ShouldBe("Total: 1,234.50");
        total.ShouldBe("Totaal: 1.234,50");
        checkout.ShouldBe("Afrekenen");
        orders.ShouldBe("Bestellingen");
        GeneratedLocalization.Total(1234.5m).ShouldBe("Total: 1,234.50");
        CultureInfo.CurrentUICulture.Name.ShouldBe("en-US");
        CultureInfo.CurrentCulture.Name.ShouldBe("en-US");
    }

    [Test]
    public async Task UseCurrentCulture_ShouldHoldAcrossAnAwait()
    {
        // Arrange
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");

        // Act: the code goes on at another moment, and maybe on another thread.
        string total;

        using (LocalizationRegistry.UseCurrentCulture(Dutch))
        {
            await Task.Delay(1).ConfigureAwait(false);
            await Task.Yield();

            total = GeneratedLocalization.Total(1234.5m);
        }

        // Assert
        total.ShouldBe("Totaal: 1.234,50");
    }

    [Test]
    public void UseCurrentCulture_WhereTheFlowOfTheExecutionContextIsSuppressed_ShouldPutTheCulturesBack()
    {
        // Arrange: no execution context to capture, so the scope can't put the one from before back, and sets the
        // cultures back one by one instead.
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");

        // Act
        string total;

        using (ExecutionContext.SuppressFlow())
        {
            using (LocalizationRegistry.UseCurrentCulture(Dutch))
                total = GeneratedLocalization.Total(1234.5m);
        }

        // Assert: Dutch inside the scope, and the cultures from before after it.
        total.ShouldBe("Totaal: 1.234,50");
        CultureInfo.CurrentUICulture.Name.ShouldBe("en-US");
        CultureInfo.CurrentCulture.Name.ShouldBe("en-US");
        GeneratedLocalization.Total(1234.5m).ShouldBe("Total: 1,234.50");
    }

    [Test]
    public void UseCurrentCulture_InsideAnotherScope_ShouldWinUntilItIsDisposed()
    {
        // Arrange
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");

        // Act
        string inner, outerAfterInner;

        using (LocalizationRegistry.UseCurrentCulture(Dutch))
        {
            using (LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("en-US")))
                inner = GeneratedLocalization.Total(1234.5m);

            outerAfterInner = GeneratedLocalization.Total(1234.5m);
        }

        // Assert
        inner.ShouldBe("Total: 1,234.50");
        outerAfterInner.ShouldBe("Totaal: 1.234,50");
    }

    [Test]
    public void UseCurrentCulture_DisposedTwice_ShouldPutCulturesBackOnce()
    {
        // Arrange
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");
        var scope = LocalizationRegistry.UseCurrentCulture(Dutch);
        scope.Dispose();

        // Act: a second dispose, after the culture changed again.
        using var inner = new CulturesScope(uiCulture: "nl-NL", culture: "nl-NL");
        scope.Dispose();

        // Assert
        CultureInfo.CurrentUICulture.Name.ShouldBe("nl-NL");
    }

    [Test]
    public void UseCurrentCulture_DisposedBeforeAScopeInsideIt_ShouldEndThatScopeToo()
    {
        // Arrange
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");
        var outer = LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("en-GB"));
        var inner = LocalizationRegistry.UseCurrentCulture(Dutch);

        // Act: the outer scope ends first, and the inner one ends after it.
        outer.Dispose();
        var uiCultureAfterOuter = CultureInfo.CurrentUICulture.Name;
        var cultureAfterOuter = CultureInfo.CurrentCulture.Name;
        var totalAfterOuter = GeneratedLocalization.Total(1234.5m);

        inner.Dispose();

        // Assert: nothing of either scope is left once the outer one ends, and ending the inner one changes nothing.
        uiCultureAfterOuter.ShouldBe("en-US");
        cultureAfterOuter.ShouldBe("en-US");
        totalAfterOuter.ShouldBe("Total: 1,234.50");
        CultureInfo.CurrentUICulture.Name.ShouldBe("en-US");
        GeneratedLocalization.Total(1234.5m).ShouldBe("Total: 1,234.50");
    }

    [Test]
    public void UseCurrentCulture_MiddleOfThreeDisposedFirst_ShouldEndTheInnermostTooAndLeaveTheOutermost()
    {
        // Arrange
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");
        var outermost = LocalizationRegistry.UseCurrentCulture(Dutch);
        var middle = LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("en-GB"));
        var innermost = LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("nl-BE"));

        // Act: the middle scope ends first, then the innermost one, and then the outermost one.
        middle.Dispose();
        var uiCultureInsideOutermost = CultureInfo.CurrentUICulture.Name;
        var cultureInsideOutermost = CultureInfo.CurrentCulture.Name;
        var totalInsideOutermost = GeneratedLocalization.Total(1234.5m);

        innermost.Dispose();
        var uiCultureAfterInnermost = CultureInfo.CurrentUICulture.Name;

        outermost.Dispose();

        // Assert: back in the outermost scope once the middle one ends, and outside every scope once that one ends.
        uiCultureInsideOutermost.ShouldBe("nl-NL");
        cultureInsideOutermost.ShouldBe("nl-NL");
        totalInsideOutermost.ShouldBe("Totaal: 1.234,50");
        uiCultureAfterInnermost.ShouldBe("nl-NL");
        CultureInfo.CurrentUICulture.Name.ShouldBe("en-US");
        CultureInfo.CurrentCulture.Name.ShouldBe("en-US");
        GeneratedLocalization.Total(1234.5m).ShouldBe("Total: 1,234.50");
    }

    [Test]
    public async Task UseCurrentCulture_DisposedWhileATaskStartedInsideItRuns_ShouldStillHoldInThatTask()
    {
        // Arrange: an email is started inside the scope, and the code that started it ends the scope before the email
        // reads its texts.
        using var _ = new CulturesScope(uiCulture: "en-US", culture: "en-US");
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<(string Checkout, string Total, string AfterScopeOfItsOwn)> email;

        using (LocalizationRegistry.UseCurrentCulture(Dutch))
        {
            email = Task.Run(async () =>
            {
                await ended.Task;

                var checkout = GeneratedLocalization.Checkout;
                var total = GeneratedLocalization.Total(1234.5m);

                // A scope of its own ends back in the scope the task was started in.
                using (LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("en-GB")))
                {
                }

                return (checkout, total, GeneratedLocalization.Checkout);
            });
        }

        // Act
        ended.SetResult();
        var (checkout, total, afterScopeOfItsOwn) = await email;

        // Assert: the email is Dutch throughout, as the cultures of its thread are, and the code that ended the scope
        // has the cultures from before it again.
        checkout.ShouldBe("Afrekenen");
        total.ShouldBe("Totaal: 1.234,50");
        afterScopeOfItsOwn.ShouldBe("Afrekenen");
        GeneratedLocalization.Total(1234.5m).ShouldBe("Total: 1,234.50");
    }

    [Test]
    [NotInParallel]
    public void UseCurrentCulture_OnThreadThatFollowsTheDefaultCultures_ShouldLeaveItFollowingThem()
    {
        // Arrange: a thread that sets no culture itself, as the UI thread of a desktop app, which follows the default
        // cultures of the process. The defaults hold for the whole process, so no other test runs next to this one.
        var american = CultureInfo.GetCultureInfo("en-US");
        var german = CultureInfo.GetCultureInfo("de-DE");
        var defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        var defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
        var ownLocal = new AsyncLocal<object?>();
        CultureInfo? uiCultureAfterDefaultChanged = null;
        CultureInfo? cultureAfterDefaultChanged = null;
        CultureInfo? uiCultureAfterScopeThatSetALocal = null;

        // Act
        try
        {
            CultureInfo.DefaultThreadCurrentUICulture = american;
            CultureInfo.DefaultThreadCurrentCulture = american;

            var thread = new Thread(() =>
            {
                using (LocalizationRegistry.UseCurrentCulture(Dutch))
                {
                }

                // A language picker that changes the defaults, as a desktop app does.
                CultureInfo.DefaultThreadCurrentUICulture = german;
                CultureInfo.DefaultThreadCurrentCulture = german;

                uiCultureAfterDefaultChanged = CultureInfo.CurrentUICulture;
                cultureAfterDefaultChanged = CultureInfo.CurrentCulture;

                // Code inside the scope that sets an AsyncLocal of its own, which the scope must leave as it is. So it
                // sets the cultures from before it.
                using (LocalizationRegistry.UseCurrentCulture(Dutch))
                    ownLocal.Value = new object();

                uiCultureAfterScopeThatSetALocal = CultureInfo.CurrentUICulture;
            });

            using (ExecutionContext.SuppressFlow())
                thread.Start();

            thread.Join();
        }
        finally
        {
            CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
            CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
        }

        // Assert
        uiCultureAfterDefaultChanged.ShouldBeSameAs(german);
        cultureAfterDefaultChanged.ShouldBeSameAs(german);
        uiCultureAfterScopeThatSetALocal.ShouldBeSameAs(german);
    }

    [Test]
    public void UseCurrentCulture_WithNull_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => LocalizationRegistry.UseCurrentCulture(null!)).ParamName.ShouldBe("culture");
    }
}
