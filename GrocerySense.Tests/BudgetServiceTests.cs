using GrocerySense.Core;
using GrocerySense.Data.Repositories;
using Microsoft.Data.Sqlite;

namespace GrocerySense.Tests;

public sealed class BudgetServiceTests : TempDirTestBase
{


    // Stamp with LOCAL now — BudgetService's "current month" is local (V3 date convention); a UtcNow stamp
    // would land these receipts in next month's key during evening rollover hours and flake the suite.
    private static void AddReceipt(SqliteConnection conn, int storeId, decimal total) =>
        AddReceiptOn(conn, storeId, total, MonthDate(DateTime.Now));

    [Fact]
    public void Status_is_unset_without_a_budget_but_still_reports_spend()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        AddReceipt(db.Conn, store, 50m);
        AddReceipt(db.Conn, store, 30m);

        var svc = new BudgetService(new ConfigStore(_dir), db.Factory);
        var status = svc.GetBudgetStatus();

        Assert.Equal("unset", status.Status);
        Assert.Null(status.Budget);
        Assert.Equal(80m, status.Spent);
        Assert.Equal(2, status.ReceiptCount);
    }

    [Fact]
    public void Status_ok_warning_over_track_pct_used()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        AddReceipt(db.Conn, store, 80m);
        var svc = new BudgetService(new ConfigStore(_dir), db.Factory);

        svc.SaveMonthlyBudget(100); // 80% used
        var ok = svc.GetBudgetStatus();
        Assert.Equal("ok", ok.Status);
        Assert.Equal(20m, ok.Remaining);
        Assert.Equal(0.80, ok.PctUsed!.Value, 6);
        Assert.False(ok.OverBudget);

        svc.SaveMonthlyBudget(90); // ~88% used
        Assert.Equal("warning", svc.GetBudgetStatus().Status);

        svc.SaveMonthlyBudget(50); // over
        var over = svc.GetBudgetStatus();
        Assert.Equal("over", over.Status);
        Assert.Equal(-30m, over.Remaining);
        Assert.True(over.OverBudget);
    }

    // Projected month-end spend = current pace held to the end of the month.
    private static decimal ExpectedProjection(decimal spent)
    {
        var now = DateTime.Now; // LOCAL — BudgetService projects off the local clock (V3 date convention)
        return decimal.Round(spent / now.Day * DateTime.DaysInMonth(now.Year, now.Month), 2);
    }

    [Fact]
    public void Projection_is_reported_even_without_a_budget()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        AddReceipt(db.Conn, store, 80m);

        var status = new BudgetService(new ConfigStore(_dir), db.Factory).GetBudgetStatus();

        Assert.Equal("unset", status.ProjectedStatus);
        Assert.Equal(ExpectedProjection(80m), status.ProjectedSpend);
    }

    [Fact]
    public void Projection_grades_over_or_ok_against_the_budget()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        AddReceipt(db.Conn, store, 80m);
        var svc = new BudgetService(new ConfigStore(_dir), db.Factory);
        var projected = ExpectedProjection(80m);

        svc.SaveMonthlyBudget((double)(projected - 10m)); // pace overshoots the budget
        Assert.Equal("over", svc.GetBudgetStatus().ProjectedStatus);

        svc.SaveMonthlyBudget((double)(projected * 2m)); // pace well under the budget
        Assert.Equal("ok", svc.GetBudgetStatus().ProjectedStatus);
    }

    [Fact]
    public void SaveMonthlyBudget_null_or_nonpositive_clears()
    {
        using var db = new TempDb();
        var svc = new BudgetService(new ConfigStore(_dir), db.Factory);
        svc.SaveMonthlyBudget(100);
        svc.SaveMonthlyBudget(0); // clears
        Assert.Equal("unset", svc.GetBudgetStatus().Status);
    }

    private static void AddReceiptOn(SqliteConnection conn, int storeId, decimal total, string date)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO receipts (store_id, purchase_date, total_amount, source) VALUES ($s, $d, $t, 'receipt')";
        cmd.Parameters.AddWithValue("$s", storeId);
        cmd.Parameters.AddWithValue("$d", date);
        cmd.Parameters.AddWithValue("$t", total);
        cmd.ExecuteNonQuery();
    }

    private static string MonthDate(DateTime d) => d.ToString("yyyy-MM") + "-15";

    [Fact]
    public void GetInflationContext_reports_yoy_and_food_rate_when_both_months_present()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        var now = DateTime.Now;
        AddReceiptOn(db.Conn, store, 120m, MonthDate(now));          // this month
        AddReceiptOn(db.Conn, store, 100m, MonthDate(now.AddYears(-1))); // same month last year

        var config = new ConfigStore(_dir);
        config.Save(config.Load() with
        {
            FoodInflationByYear = new Dictionary<string, double> { [now.Year.ToString()] = 4.3 },
        });

        var ctx = new BudgetService(config, db.Factory).GetInflationContext();

        Assert.True(ctx.EnoughHistory);
        Assert.Equal(20.0, ctx.SpendYoyPct!.Value, 6); // (120-100)/100
        Assert.Equal(4.3, ctx.FoodInflationPct);
    }

    [Fact]
    public void GetInflationContext_is_empty_without_a_prior_year_month()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        AddReceiptOn(db.Conn, store, 120m, MonthDate(DateTime.Now)); // this month only

        var ctx = new BudgetService(new ConfigStore(_dir), db.Factory).GetInflationContext();

        Assert.False(ctx.EnoughHistory);
        Assert.Null(ctx.SpendYoyPct);
        Assert.Null(ctx.FoodInflationPct);
    }

    [Fact]
    public void GetInflationContext_is_empty_without_a_current_month()
    {
        using var db = new TempDb();
        var store = StoresRepo.CreateStore(db.Conn, "Loblaws").Id;
        AddReceiptOn(db.Conn, store, 100m, MonthDate(DateTime.Now.AddYears(-1))); // prior year only

        var ctx = new BudgetService(new ConfigStore(_dir), db.Factory).GetInflationContext();

        Assert.False(ctx.EnoughHistory);
        Assert.Null(ctx.SpendYoyPct);
    }
}
