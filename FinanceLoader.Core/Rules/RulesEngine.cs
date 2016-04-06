namespace FinanceLoader.Core.Rules
{
    class RulesEngine
    {
        private static class Tags
        {
            public const string Utilities = "Utilities";
            public const string Recurring = "Recurring";
        }

        private static class Categories
        {
            public const string Auto = "Auto";
            public const string Booze = "Booze";
            public const string Cable = "Cable";
            public const string Cash = "Cash";
            public const string Cell = "Cell";
            public const string Electricity = "Electricity";
            public const string Entertainment = "Entertainment";
            public const string Gas = "Gas";
            public const string Golf = "Golf";
            public const string Groceries = "Groceries";
            public const string HardGoods = "Hard Goods";
            public const string Income = "Income";
            public const string Insurance = "Insurance";
        }

        private AccountRule[] Rules =
        {
            // auto
            new AccountRule(@"VOLKSWAGEN", Categories.Auto),
            new AccountRule(@"VW CREDIT", Categories.Auto, Tags.Recurring),

            new AccountRule(@"CROSSROA", Categories.Auto),
            new AccountRule(@"CROSSROA", Categories.Auto, Tags.Recurring),

            new AccountRule(@"AUTOPARK HONDA", Categories.Auto),

            // booze
            new AccountRule(@"ABC", Categories.Booze),

            // cable
            new AccountRule(@"TIME WARNER CABLE", Categories.Cable,
                Tags.Utilities, Tags.Recurring),

            // cash
            new AccountRule(@"ATM WITHDRAWAL", Categories.Cash),

            // cell
            new AccountRule(@"TMOBILE", Categories.Cell,
                Tags.Utilities, Tags.Recurring),

            // electricity
            new AccountRule(@"PROGRESS", Categories.Electricity, Tags.Utilities),

            // entertainment
            new AccountRule(@"MUSEUM", Categories.Entertainment),
            new AccountRule(@"ETIX", Categories.Entertainment),
            new AccountRule(@"CINEMA", Categories.Entertainment),
            new AccountRule(@"CORN MAIZE", Categories.Entertainment),
            new AccountRule(@"PARKS", Categories.Entertainment),
            new AccountRule(@"TOWN OF CARY-PARK", Categories.Entertainment),    // may be confused with parking
            new AccountRule(@"PARKS", Categories.Entertainment),
            new AccountRule(@"TRIANGLE ROCK CLUB", Categories.Entertainment, Tags.Recurring),
            new AccountRule(@"AQUARI", Categories.Entertainment),

            // gas
            new AccountRule(@"CIRCLE K", Categories.Gas),
            new AccountRule(@"SHELL SERVICE", Categories.Gas),
            new AccountRule(@"SHELL OIL", Categories.Gas),
            new AccountRule(@"WILCO", Categories.Gas),
            new AccountRule(@"CRUIZERS", Categories.Gas),
            new AccountRule(@"SPEEDWAY", Categories.Gas),
            new AccountRule(@"SHEETZ", Categories.Gas),
            new AccountRule(@"EXXONMOBILE", Categories.Gas),
            new AccountRule(@"COSTCO GAS", Categories.Gas),
            new AccountRule(@"KANGAROO EXPRESS", Categories.Gas),

            // golf
            new AccountRule(@"GOLF CLUB", Categories.Golf),

            // groceries
            new AccountRule { Description = @"COSTCO", Debit = new ValueRule(max: 700), Actions = { new CategorizeAction(Categories.Groceries)} },
            new AccountRule(@"FOOD LION", Categories.Groceries),
            new AccountRule(@"HARRIS TEETER", Categories.Groceries),
            new AccountRule(@"WALGREENS", Categories.Groceries),
            new AccountRule(@"TRADER JOE", Categories.Groceries),
            new AccountRule(@"EARTH FARE", Categories.Groceries),
            new AccountRule(@"KROGER", Categories.Groceries),
            new AccountRule(@"RITE.?AID", Categories.Groceries),
            new AccountRule(@"WAL.?MART", Categories.Groceries),
            new AccountRule(@"WM SUPER.?CENTER", Categories.Groceries),
            new AccountRule(@"VEND", Categories.Groceries), // assume vending?
            new AccountRule(@"MINI./MART", Categories.Groceries),

            // hard goods
            new AccountRule(@"AMAZON", Categories.HardGoods),
            new AccountRule(@"ANN TAYLOR", Categories.HardGoods),
            new AccountRule(@"BANANA REPUBLIC", Categories.HardGoods),
            new AccountRule(@"BARNES.*NOBLE", Categories.HardGoods),
            new AccountRule(@"BED BATH & BEYOND", Categories.HardGoods),            
            new AccountRule(@"BEST BUY", Categories.HardGoods),
            new AccountRule(@"BEALLS", Categories.HardGoods),
            new AccountRule(@"CELLULAR", Categories.HardGoods),
            new AccountRule(@"CHILDRENS PLACE", Categories.HardGoods),
            new AccountRule { Description = @"COSTCO", Debit = new ValueRule(min: 700.01m), Actions = { new CategorizeAction(Categories.HardGoods)} },
            new AccountRule(@"CRAZY 8", Categories.HardGoods),
            new AccountRule(@"DOLLAR", Categories.HardGoods),
            new AccountRule(@"DOLRTREE", Categories.HardGoods),
            new AccountRule(@"FAMOUS FOOTWEAR", Categories.HardGoods),
            new AccountRule(@"GAP", Categories.HardGoods),
            new AccountRule(@"GYMBOREE", Categories.HardGoods),
            new AccountRule(@"HOME DEPOT", Categories.HardGoods),
            new AccountRule(@"JC.?PENNY", Categories.HardGoods),
            new AccountRule(@"LEVIS", Categories.HardGoods),
            new AccountRule(@"LOWES", Categories.HardGoods),
            new AccountRule(@"MARSHALLS", Categories.HardGoods),
            new AccountRule(@"MONOPRICE", Categories.HardGoods),
            new AccountRule(@"ONCE UPON A CHILD", Categories.HardGoods),
            new AccountRule(@"OUTFITTERS", Categories.HardGoods),
            new AccountRule(@"PERFECT PIECE", Categories.HardGoods),
            new AccountRule(@"QUICKGIFTS", Categories.HardGoods),
            new AccountRule(@"RUE21", Categories.HardGoods),
            new AccountRule(@"SHOE", Categories.HardGoods),
            new AccountRule(@"STAPLES", Categories.HardGoods),
            new AccountRule(@"STEIN MART", Categories.HardGoods),
            new AccountRule(@"TARGET", Categories.HardGoods),
            new AccountRule(@"TOYS.?R.?US", Categories.HardGoods),
            new AccountRule(@"THE LIMITED", Categories.HardGoods),
            new AccountRule(@"THE PURPLE POLKA DOT", Categories.HardGoods),
            new AccountRule(@"THIRTY-ONE", Categories.HardGoods),
            new AccountRule(@"UPPABABY", Categories.HardGoods),

            // income
            new AccountRule(@"INFUSION", Categories.Income),

            // insurance
            new AccountRule(@"STATE FARM", Categories.Insurance),
        };

    }
}
