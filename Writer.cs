using System.Numerics;
using Microsoft.Extensions.Configuration;

namespace InvestmentViewer;

public static class Writer
{
    private const string Tab = "    ";
    private const string Underline = "\x1B[4m";
    private const string Reset = "\x1B[0m";
    private static readonly int WidthSmall;
    private static readonly int WidthNormal;

    private static readonly char PortfolioSeparatorChar;
    private static readonly int PortfolioSeparatorWidth;
    private static readonly ConsoleColor PortfolioSeparatorColor;
    private static readonly ConsoleColor PortfolioMessageColour;

    private static readonly char InvestmentSeparatorChar;
    private static readonly int InvestmentSeparatorWidth;
    private static readonly ConsoleColor InvestmentSeparatorColor;
    private static readonly ConsoleColor InvestmentMessageColour;

    private static readonly char HoldingSeparatorChar;
    private static readonly int HoldingSeparatorWidth;
    private static readonly ConsoleColor HoldingSeparatorColor;
    private static readonly ConsoleColor HoldingMessageColour;

    private static readonly int ContributionWriteLimit;

    private enum Position
    {
        Left,
        Center,
        Right
    }

    static Writer()
    {
        IConfigurationRoot config = ConfigFactory.Create();
        int.TryParse(config["General:width_small"], out WidthSmall);
        int.TryParse(config["General:width_normal"], out WidthNormal);

        PortfolioSeparatorChar = config["Portfolio:separator_char"][0];
        int.TryParse(config["Portfolio:separator_width"], out PortfolioSeparatorWidth);
        Enum.TryParse(config["Portfolio:separator_colour"] , out PortfolioSeparatorColor);
        Enum.TryParse(config["Portfolio:message_colour"], out PortfolioMessageColour);

        InvestmentSeparatorChar = config["Investment:separator_char"][0];
        int.TryParse(config["Investment:separator_width"], out InvestmentSeparatorWidth);
        Enum.TryParse(config["Investment:separator_colour"] , out InvestmentSeparatorColor);
        Enum.TryParse(config["Investment:message_colour"] , out InvestmentMessageColour);

        HoldingSeparatorChar = config["Holding:separator_char"][0];
        int.TryParse(config["Holding:separator_width"], out HoldingSeparatorWidth);
        Enum.TryParse(config["Holding:separator_colour"] , out HoldingSeparatorColor);
        Enum.TryParse(config["Holding:message_colour"], out HoldingMessageColour);

        int.TryParse(config["Report:contribution_write_limit"], out ContributionWriteLimit);
    }

    private static void WriteHeader(string message,char c, int repeat,
        ConsoleColor lineColour = ConsoleColor.White,
        ConsoleColor messageColour = ConsoleColor.White,
        bool upperCase = false)
    {
        Console.ForegroundColor = lineColour;
        WriteSeparator(c, repeat);

        Console.ForegroundColor = messageColour;
        if (upperCase)
        {
            Console.WriteLine(message.ToUpper());
        }
        else
        {
            Console.WriteLine(message);
        }

        Console.ForegroundColor = lineColour;
        WriteSeparator(c, repeat);
        Console.ResetColor();
    }

    public static void WriteSeparator(char c, int repeat)
    {
        string result = string.Empty;
        for (int i = 0; i < repeat; i++)
        {
            result += c;
        }
        Console.WriteLine(result);

    }

    public static void WritePortfolios(List<Portfolio> portfolios)
    {
        foreach(var portfolio in portfolios)
        {
            WriteHeader($"{Tab}{portfolio.Name}",
                PortfolioSeparatorChar,
                PortfolioSeparatorWidth,
                PortfolioSeparatorColor,
                PortfolioMessageColour, true);

            WriteInvestment(portfolio);
            Console.WriteLine();
        }
    }

    private static void WriteInvestment(Portfolio portfolio)
    {
        string output = "";
        foreach (var investment in portfolio.InvestmentByCurrency)
        {
            WriteHeader($"{Tab}Currency {investment.Key}", InvestmentSeparatorChar, InvestmentSeparatorWidth,
                InvestmentSeparatorColor,
                InvestmentMessageColour,
                false
            );

            decimal deposits = investment.Value.Contributions.Sum(x => x.Value.Deposit);
            decimal withdrwals = investment.Value.Contributions.Sum(x => x.Value.Withdrawal);
            decimal netDeposits = deposits - withdrwals;
            decimal cash = investment.Value.Cash;
            decimal profits = investment.Value.Holdings.Sum(x => x.Value.SalesProfit);
            decimal payouts = investment.Value.Holdings.Sum(x => x.Value.Payout);
            decimal bookValue = investment.Value.Holdings.Sum(x => x.Value.CostTotal);

            output = "{0}{1}{2}";
            Console.WriteLine(output, Tab, WriteLabel("Deposits", WidthNormal), WriteNumeric(deposits, WidthNormal));
            Console.WriteLine(output, Tab, WriteLabel("Withdrawal", WidthNormal), WriteNumeric(withdrwals, WidthNormal));
            Console.WriteLine(output, Tab, WriteLabel("Net Deposits", WidthNormal), WriteNumeric(netDeposits, WidthNormal));
            Console.WriteLine();

            Console.WriteLine(output, Tab, WriteLabel("Payouts", WidthNormal), WriteNumeric(payouts, WidthNormal));
            Console.WriteLine(output, Tab, WriteLabel("Sales Profits", WidthNormal), WriteNumeric(profits, WidthNormal));
            Console.WriteLine();

            Console.WriteLine(output, Tab, WriteLabel("Book Value", WidthNormal), WriteNumeric(bookValue, WidthNormal));
            Console.WriteLine(output, Tab, WriteLabel("Market Value", WidthNormal),
                WriteLabel(investment.Value.Holdings.Sum(x=> x.Value.MarketValue()).ToString("N2"),
                    WidthNormal, Position.Right));
            Console.WriteLine(output, Tab, WriteLabel("Open Profit", WidthNormal),
                WriteNumeric(investment.Value.Holdings.Sum(x=> x.Value.OpenProfit()), WidthNormal));
            Console.WriteLine();

            Console.WriteLine(output, Tab, WriteLabel("Cash", WidthNormal), WriteNumeric(cash, WidthNormal));
            Console.WriteLine();

            decimal currentValue = investment.Value.Holdings.Sum(x => x.Value.CostTotal)
                                 + investment.Value.Holdings.Sum(x => x.Value.OpenProfit())
                                 + investment.Value.Cash;

            decimal currentValuePercentage = 0;
            if (investment.Value.Contributions.Values.Sum(x => x.Deposit) > 0)
            {
                currentValuePercentage = currentValue / investment.Value.Contributions.Sum(x => x.Value.Deposit);
            }

            Console.WriteLine(output, Tab, WriteLabel("Current Value", WidthNormal), WriteNumeric(currentValue, WidthNormal));

            Console.WriteLine(output, Tab, WriteLabel("% of Deposit", WidthNormal), WriteLabel( currentValuePercentage.ToString("P1"), WidthNormal, Position.Right));
            Console.WriteLine();

            decimal totalReturn = investment.Value.Holdings.Sum(x => x.Value.Payout)
                                  + investment.Value.Holdings.Sum(x => x.Value.SalesProfit)
                                  + investment.Value.Holdings.Sum(x => x.Value.OpenProfit());

            decimal totalRetrunPercentage = 0;
            if(investment.Value.Contributions.Sum(x=>x.Value.Deposit) > 0)
            {
                totalRetrunPercentage = totalReturn / investment.Value.Contributions.Sum(x=>x.Value.Deposit);
                
            }
                
            Console.WriteLine(output, Tab, WriteLabel("Total Return", WidthNormal), WriteNumeric(totalReturn, WidthNormal));
            Console.WriteLine(output, Tab, WriteLabel("% of Deposit", WidthNormal), WriteLabel( totalRetrunPercentage.ToString("P1"), WidthNormal, Position.Right));
            Console.WriteLine();

            WriteHoldings(investment.Value);

        }
    }

    private static void WriteHoldings(Investment investment)
    {
        Dictionary<string, Holding> holdings = investment.Holdings;
        IEnumerable<KeyValuePair<string, Holding>> aboveZero = holdings.Where(x => x.Value.Quantity > 0).OrderBy(x=> x.Key);

        if (aboveZero.Count() > 0)
        {
            WriteTableHoldingCurrent(aboveZero);
        }

        if(holdings.Count() > 0)
        {
            WriteTableHoldings(investment);
        }

    }

    private static void WriteTableHoldingCurrent(IEnumerable<KeyValuePair<string, Holding>> holdings)
    {
        string template= "_{0}{1}_{2}_{3}_{4}_{5}_{6}_{7}_{8}{9}_";
        string header = template.Replace('_',' ');
        string row = template.Replace('_', '|');

        Console.WriteLine(header,
            Underline,
            WriteLabel("Name", WidthSmall, Position.Center),
            WriteLabel("Quantity", WidthNormal, Position.Center),
            WriteLabel("Cost Per", WidthSmall, Position.Center),
            WriteLabel("Market Value", WidthNormal, Position.Center),
            WriteLabel("Book Value", WidthNormal, Position.Center),
            WriteLabel("Market Value", WidthNormal, Position.Center),
            WriteLabel("Open Profit", WidthNormal, Position.Center),
            WriteLabel("% of Deposit", WidthSmall, Position.Center),
            Reset
        );

        foreach (var ticker in holdings)
        {
            Console.WriteLine(row,
                Underline,
                WriteLabel(ticker.Key, WidthSmall),
                WriteNumeric(ticker.Value.Quantity, WidthNormal),
                WriteLabel(ticker.Value.CostPer().ToString("N2"), WidthSmall,Position.Right),
                WriteLabel(ticker.Value.MarketPrice.ToString("N2"), WidthNormal, Position.Right),
                WriteNumeric(ticker.Value.CostTotal, WidthNormal),
                WriteNumeric(ticker.Value.MarketValue(), WidthNormal),
                WriteNumeric(ticker.Value.OpenProfit(), WidthNormal),
                WriteLabel($"{ticker.Value.MarketValue() / ticker.Value.CostTotal - 1:P1}",
                    WidthSmall, Position.Right),
                Reset
            );
        }

        Console.WriteLine();
    }

    private static void WriteTableHoldings(Investment investment)
    {
        Dictionary<string, Holding> holdings = investment.Holdings;

        string template= "_{0}{1}_{2}_{3}_{4}_{5}_{6}_{7}_{8}_{9}{10}_";
        string header = template.Replace('_',' ');
        string row = template.Replace('_', '|');

        Console.WriteLine(header,
            Underline, WriteLabel("Name", WidthSmall, Position.Center),
            WriteLabel("Quantity", WidthNormal, Position.Center),
            WriteLabel("Cost Per", WidthSmall, Position.Center),
            WriteLabel("Book Value", WidthNormal, Position.Center),
            WriteLabel("Payout", WidthNormal, Position.Center),
            WriteLabel("Sales Profit", WidthNormal, Position.Center),
            WriteLabel("Open Profit", WidthNormal, Position.Center),
            WriteLabel("Total Profit", WidthNormal, Position.Center),
            WriteLabel("% of Deposit", WidthSmall, Position.Center),
            Reset
        );

        foreach (var ticker in holdings.Keys.Order())
        {
            decimal percentage = 0;
            if (investment.Contributions.Sum(x => x.Value.Deposit) > 0)
            {
                percentage = (holdings[ticker].TotalProfit() / investment.Contributions.Sum(x => x.Value.Deposit));
            }

            Console.WriteLine(row,
                Underline, WriteLabel(ticker, WidthSmall),
                WriteNumeric(holdings[ticker].Quantity, WidthNormal),
                WriteNumeric(holdings[ticker].CostPer(), WidthSmall),
                WriteNumeric(holdings[ticker].CostTotal, WidthNormal),
                WriteNumeric(holdings[ticker].Payout, WidthNormal),
                WriteNumeric(holdings[ticker].SalesProfit, WidthNormal),
                WriteNumeric(holdings[ticker].OpenProfit(), WidthNormal),
                WriteNumeric(holdings[ticker].TotalProfit(), WidthNormal),
                WriteLabel(percentage.ToString("P1") , WidthSmall, Position.Center),
                Reset
            );

        }

        Console.WriteLine();
    }

    private static string WriteNumeric<T>(T value, int width) where T : INumber<T>
    {

        char[] result = new char[width];
        string valueAsString = value.ToString();

        if(typeof(T) == typeof(decimal))
        {
            IFormattable formattable = value;
            valueAsString = ((decimal)formattable).ToString("N2");
        }

        if (valueAsString.Length > width) { throw new Exception("Can not write numeric value is too wide"); }

        int difference = width - valueAsString.Length;

        for (int i = valueAsString.Length - 1; i > -1; i--)
        {
            result[i + difference] = valueAsString[i];
        }

        for(int i = 0; i < difference; i++)
        {
            result[i] = ' ';
        }

        return new string(result);
    }

    private static string WriteLabel(string value, int width, Position position = Position.Left)
    {
        if (value.Length > width) { throw new Exception("Can not write label value is too wide"); }
        char[] result = new char[width];

        switch (position)
        {
            case Position.Left:
                for (int i = 0; i < value.Length; i++)
                {
                    result[i] = value[i];
                }
                for (int i = value.Length; i < width; i++)
                {
                    result[i] = ' ';
                }
                break;

            case Position.Center:
                int leftPadCount = (width - value.Length) / 2;
                for (int i = 0; i < width; i++)
                {
                    result[i] = ' ';
                }

                for (int i = 0; i < value.Length; i++)
                {
                    result[i + leftPadCount] = value[i];
                }

                break;

            case Position.Right:
                int difference = width - value.Length;

                for (int i = value.Length - 1; i > -1; i--)
                {
                    result[i + difference] = value[i];
                }

                for (int i = 0; i < difference; i++)
                {
                    result[i] = ' ';
                }
                break;
        }

        return new string(result);
    }
    
    public static void WriteContributions(Portfolio portfolio)
    {
        WriteHeader($"{Tab}Contributions",
            PortfolioSeparatorChar,
            PortfolioSeparatorWidth,
            PortfolioSeparatorColor,
            PortfolioMessageColour, true);
        
        Dictionary<int, Contribution> contributions = portfolio.InvestmentByCurrency["CAD"].Contributions;
        Dictionary<int, decimal> contributionIncreases = Methods.GetContributionIncreases();
        
        int yearStart = contributionIncreases.Min(x => x.Key);
        int yearEnd = contributionIncreases.Max(x => x.Key);

        if (yearStart == 0)
        {
            Console.WriteLine("Check contribution file for missing data");
            return;
        }
        
        decimal balance = 0;
        decimal contributionRoom = 0; 
        decimal roomIncrease = 0;
        decimal deposits = 0;
        decimal withdrawal = 0;

        for (int i = yearStart; i <= yearEnd; i++)
        {
            if (contributionIncreases.ContainsKey(i) == false)
            {
                throw new Exception($"Could not find year {i} in contribution file");
            }

            if (contributions.ContainsKey(i) == false)
            {
                throw new Exception($"Could not find year {i} in portfolio data");
            }
            
            roomIncrease = contributionIncreases[i];
            balance += roomIncrease;
            deposits = contributions[i].Deposit;
            contributionRoom = balance - deposits;
            withdrawal = contributions[i].Withdrawal;

            if ( i > yearEnd - ContributionWriteLimit && i <= yearEnd) 
            {
                Console.WriteLine($"{Tab}{WriteLabel("Year", WidthNormal)}{WriteNumeric(i,WidthNormal)}");
                Console.WriteLine($"{Tab}{WriteLabel("Increase",WidthNormal)}{WriteNumeric(roomIncrease,WidthNormal)}");
                Console.WriteLine($"{Tab}{WriteLabel("Balance",WidthNormal)}{WriteNumeric(balance, WidthNormal)}");
                Console.WriteLine($"{Tab}{WriteLabel("Deposits",WidthNormal)}{WriteNumeric(deposits, WidthNormal)}");
                Console.WriteLine($"{Tab}{WriteLabel("Room Available",WidthNormal)}{WriteNumeric(contributionRoom, WidthNormal)}");
                Console.WriteLine($"{Tab}{WriteLabel("Withdrawal",WidthNormal)}{WriteNumeric(withdrawal, WidthNormal)}\n");
            }
            
            // set balance
            balance = contributionRoom + withdrawal;
        }
    }
}
