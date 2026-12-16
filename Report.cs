using Microsoft.Extensions.Configuration;

namespace InvestmentViewer;

public static class Report
{
    public static async Task Run()
    {
        bool includeMarketData;
        bool includeTotal;
        bool includeContributions;

        IConfigurationRoot config = ConfigFactory.Create();
        bool.TryParse(config["Report:include_market_data"], out includeMarketData);
        bool.TryParse(config["Report:include_total"], out includeTotal);
        bool.TryParse(config["Report:include_contributions"], out includeContributions);
            
        Console.Clear();

        if (includeTotal == false && includeContributions == true)
        {
            Console.WriteLine("Mismatch in ini file with include_total and include_contributions. \nContributions requires totals to be set to true to function");
            return;
        }
        
        Task<Dictionary<string, decimal>> getStockQuotes = null;
        if (includeMarketData)
        {
            getStockQuotes = Methods.GetStockQuotes();
        }    
        
        string[] files = Methods.GetFiles();
        Task<Portfolio>[] tasks = new Task<Portfolio>[files.Length];

        if (files.Length == 0)
        {
            Console.WriteLine("No Files Found");
            return;
        }

        for (int i = 0; i < files.Length; i++)
        {
            int index = i;
            tasks[i] = Task.Run<Portfolio>(() =>
            {
                return Methods.GetPortfolio(files[index]);
            });
        }

        List<Portfolio> portfolios = (await Task.WhenAll(tasks)).ToList();

        Portfolio total = new Portfolio();
        if (includeTotal)
        {
            total = Methods.Merge(portfolios);
            portfolios.Add(total);
        }
        
        Dictionary<string, decimal> quotes = new Dictionary<string, decimal>(); 
        if (includeMarketData)
        {
            quotes = await getStockQuotes;
            Methods.UpdateMarketPrice(portfolios, quotes);
        }

        Writer.WritePortfolios(portfolios);
        if (includeTotal && includeContributions)
        {
            Writer.WriteContributions(total);
        }

        Console.Read();
    }
}