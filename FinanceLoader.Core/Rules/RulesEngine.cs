using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    public class RulesEngine
    {
        private static class Tags
        {
            public const string Utilities = "Utilities";
            public const string Recurring = "Recurring";
        }

        private static class Categories
        {
            public const string Memberships = "Memberships";
            public const string PersonalCare = "PersonalCare";
            public const string NaturalGas = "NaturalGas";
            public const string Rent = "Rent";
            public const string Restaurants = "Restaurants";
            public const string School = "School";
            public const string Transfer = "Transfer";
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
            public const string Lunch = "Lunch";
            public const string Transportation = "Transportation";
            public const string Travel = "Travel";
            public const string Medical = "Medical";
            public const string Water = "Water";
        }

        private readonly IAccountRule[] _rules =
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
            new AccountRule(@"TOWN OF CARY-PARK", Categories.Entertainment) {Precedence = 2},    // may be confused with parking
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
            new AccountRule(@"GLF", Categories.Golf),

            // groceries
            new AccountRule { Description = @"COSTCO", Debit = new ValueRule(max: 700), Actions = { new CategorizeAction(Categories.Groceries)}, Precedence = 2 },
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
            new AccountRule(@"INTEREST", Categories.Income) { Precedence = 2 },

            // insurance
            new AccountRule(@"STATE FARM", Categories.Insurance),

            // lunch
            new AccountRule(@"BOJANGLES", Categories.Lunch),
            new AccountRule(@"CHARGRILL", Categories.Lunch),
            new AccountRule(@"CHICKFILA", Categories.Lunch),
            new AccountRule(@"CHIPOTLE", Categories.Lunch),
            new AccountRule(@"JIMMY JOHNS", Categories.Lunch),
            new AccountRule(@"MOONLIGHT PIZZA", Categories.Lunch),
            new AccountRule(@"METLIFE CAFE", Categories.Lunch),
            new AccountRule(@"NOODLES", Categories.Lunch),
            new AccountRule(@"RAMS HEAD DININ", Categories.Lunch),

            // medical
            new AccountRule(@"DOCTORS EXPRESS", Categories.Medical),

            // memberships
            new AccountRule(@"WEE PLAY", Categories.Memberships),
            new AccountRule(@"CARE.COM", Categories.Memberships),
            new AccountRule(@"ANNUAL FEE", Categories.Memberships),

            // personal care
            new AccountRule(@"SALON", Categories.PersonalCare),

            // natural gas
            new AccountRule(@"PSNC", Categories.NaturalGas, Tags.Utilities),

            // rent
            new AccountRule(@"SCHAMBS", Categories.Rent),
            new AccountRule { Description = @"CHECK", Debit = new ValueRule(value: 1595m), Actions = { new CategorizeAction(Categories.Rent)} },

            // restaurants
            new AccountRule(@"CHILIS", Categories.Restaurants),
            new AccountRule(@"BRAVOS", Categories.Restaurants),
            new AccountRule(@"CITY BARBEQUE", Categories.Restaurants),
            new AccountRule(@"PIZZA HUT", Categories.Restaurants),
            new AccountRule(@"BURGERFI", Categories.Restaurants),
            new AccountRule(@"FIREHOUSE SUBS", Categories.Restaurants),
            new AccountRule(@"AROMA INDIAN", Categories.Restaurants),
            new AccountRule(@"BIRYANI", Categories.Restaurants),
            new AccountRule(@"WILD WING", Categories.Restaurants),
            new AccountRule(@"UMSTEAD", Categories.Restaurants),
            new AccountRule(@"STARBUCKS", Categories.Restaurants),
            new AccountRule(@"EMPANADAS", Categories.Restaurants),
            new AccountRule(@"DELI", Categories.Restaurants),
            new AccountRule(@"MELLOW MUSHROOM", Categories.Restaurants),
            new AccountRule(@"MOREHEAD", Categories.Restaurants),
            new AccountRule(@"PG WERTH", Categories.Restaurants),
            new AccountRule(@"GRILL", Categories.Restaurants) { Precedence = 2 },
            new AccountRule(@"SHRIMP & CO", Categories.Restaurants),
            new AccountRule(@"THE PRETZEL", Categories.Restaurants),
            new AccountRule(@"FLYING BISCUIT", Categories.Restaurants),
            new AccountRule(@"MCDONALD", Categories.Restaurants),
            new AccountRule(@"CAROLINA ALE", Categories.Restaurants),
            new AccountRule(@"SUBWAY", Categories.Restaurants),
            new AccountRule(@"REGGIOS", Categories.Restaurants),
            new AccountRule(@"CRACKER BARREL", Categories.Restaurants),

            // school
            new AccountRule { Description = @"CHECK", Debit = new ValueRule(value: 455), Actions = { new CategorizeAction(Categories.School)} },
            new AccountRule { Description = @"CHECK", Debit = new ValueRule(value: 1155), Actions = { new CategorizeAction(Categories.School)} },

            // transfer
            new AccountRule(@"TRANSFER", Categories.Transfer),
            new AccountRule(@"TRNSFR", Categories.Transfer),
            new AccountRule(@"PAYMENT", Categories.Transfer) { Precedence = 2 },
            new AccountRule(@"FED WIRE OUT", Categories.Transfer),
            new AccountRule(@"SECUREDCAR", Categories.Transfer),
            //new AccountCheckTransferRule(), 

            // travel
            new AccountRule(@"UNITED", Categories.Travel),
            new AccountRule(@"EXPEDIA", Categories.Travel),
            new AccountRule(@"DELTA", Categories.Travel),
            new AccountRule(@"RAMADA INN", Categories.Travel),
            new AccountRule(@"GATE", Categories.Travel),

            // transportation
            new AccountRule(@"UBER", Categories.Transportation),
            new AccountRule(@"PARKI", Categories.Transportation),

            // water
            new AccountRule(@"TOWN.?OF.?CARY", Categories.Water, Tags.Utilities) { Precedence = 3 },
        };

        public Transaction[] Execute(Transaction[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                var matchedRules = new List<IAccountRule>();
                int matches = 0;
                foreach (var rule in _rules)
                {
                    if (rule.IsMatch(i, data))
                    {
                        matchedRules.Add(rule);
                        matches++;
                    }
                }

                if (matchedRules.Count != 0)
                {
                    // execute only rules with the lowest precedence
                    int minPrecedence = matchedRules.Min(r => r.Precedence);
                    int matchedPrecedence = 0;
                    foreach (var rule in matchedRules.Where(r => r.Precedence == minPrecedence))
                    {
                        rule.Exeucte(i, data);
                        matchedPrecedence++;
                    }

                    Trace.TraceInformation("Matched: " + matches + " rules, executing: " + matchedPrecedence +
                                           " to data: " + data[i]);
                }
                else
                {
                    Trace.TraceInformation("No rules matched data: " + data[i]);
                }
            }

            return data;
        }
    }
}
