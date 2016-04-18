using System;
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

        private static readonly ITransactionRule[] HardCodedRules =
        {
            // auto
            new TransactionRule(@"VOLKSWAGEN", Categories.Auto),
            new TransactionRule(@"VW CREDIT", Categories.Auto, Tags.Recurring),
            new TransactionRule(@"FORD CREDIT", Categories.Auto, Tags.Recurring),

            new TransactionRule(@"CROSSROA", Categories.Auto),

            new TransactionRule(@"AUTOPARK HONDA", Categories.Auto),

            // booze
            new TransactionRule(@"ABC", Categories.Booze),

            // cable
            new TransactionRule(@"TIME WARNER CABLE", Categories.Cable,
                Tags.Utilities, Tags.Recurring),

            // cash
            new TransactionRule(@"ATM WITHDRAWAL", Categories.Cash),

            // cell
            new TransactionRule(@"TMOBILE", Categories.Cell,
                Tags.Utilities, Tags.Recurring),

            // electricity
            new TransactionRule(@"PROGRESS", Categories.Electricity, Tags.Utilities),

            // entertainment
            new TransactionRule(@"MUSEUM", Categories.Entertainment),
            new TransactionRule(@"ETIX", Categories.Entertainment),
            new TransactionRule(@"CINEMA", Categories.Entertainment),
            new TransactionRule(@"CORN MAIZE", Categories.Entertainment),
            new TransactionRule(@"TOWN OF CARY-PARK", Categories.Entertainment) {Precedence = 2},    // may be confused with parking
            new TransactionRule(@"PARKS", Categories.Entertainment),
            new TransactionRule(@"TRIANGLE ROCK CLUB", Categories.Entertainment, Tags.Recurring),
            new TransactionRule(@"AQUARI", Categories.Entertainment),

            // gas
            new TransactionRule(@"CIRCLE K", Categories.Gas),
            new TransactionRule(@"SHELL SERVICE", Categories.Gas),
            new TransactionRule(@"SHELL OIL", Categories.Gas),
            new TransactionRule(@"WILCO", Categories.Gas),
            new TransactionRule(@"CRUIZERS", Categories.Gas),
            new TransactionRule(@"SPEEDWAY", Categories.Gas),
            new TransactionRule(@"SHEETZ", Categories.Gas),
            new TransactionRule(@"EXXONMOBILE", Categories.Gas),
            new TransactionRule(@"COSTCO GAS", Categories.Gas),
            new TransactionRule(@"KANGAROO EXPRESS", Categories.Gas),

            // golf
            new TransactionRule(@"GOLF CLUB", Categories.Golf),
            new TransactionRule(@"GLF", Categories.Golf),

            // groceries
            new TransactionRule { Description = @"COSTCO", Debit = new ValueRule(max: 700), Actions = { new CategorizeAction(Categories.Groceries)}, Precedence = 2 },
            new TransactionRule(@"FOOD LION", Categories.Groceries),
            new TransactionRule(@"HARRIS TEETER", Categories.Groceries),
            new TransactionRule(@"WALGREENS", Categories.Groceries),
            new TransactionRule(@"TRADER JOE", Categories.Groceries),
            new TransactionRule(@"EARTH FARE", Categories.Groceries),
            new TransactionRule(@"KROGER", Categories.Groceries),
            new TransactionRule(@"RITE.?AID", Categories.Groceries),
            new TransactionRule(@"WAL.?MART", Categories.Groceries),
            new TransactionRule(@"WM SUPER.?CENTER", Categories.Groceries),
            new TransactionRule(@"VEND", Categories.Groceries), // assume vending?
            new TransactionRule(@"MINI./MART", Categories.Groceries),

            // hard goods
            new TransactionRule(@"AMAZON", Categories.HardGoods),
            new TransactionRule(@"ANN TAYLOR", Categories.HardGoods),
            new TransactionRule(@"BANANA REPUBLIC", Categories.HardGoods),
            new TransactionRule(@"BARNES.*NOBLE", Categories.HardGoods),
            new TransactionRule(@"BED BATH & BEYOND", Categories.HardGoods),
            new TransactionRule(@"BEST BUY", Categories.HardGoods),
            new TransactionRule(@"BEALLS", Categories.HardGoods),
            new TransactionRule(@"CELLULAR", Categories.HardGoods),
            new TransactionRule(@"CHILDRENS PLACE", Categories.HardGoods),
            new TransactionRule { Description = @"COSTCO", Debit = new ValueRule(min: 700.01m), Actions = { new CategorizeAction(Categories.HardGoods)} },
            new TransactionRule(@"CRAZY 8", Categories.HardGoods),
            new TransactionRule(@"DOLLAR", Categories.HardGoods),
            new TransactionRule(@"DOLRTREE", Categories.HardGoods),
            new TransactionRule(@"FAMOUS FOOTWEAR", Categories.HardGoods),
            new TransactionRule(@"GAP", Categories.HardGoods),
            new TransactionRule(@"GYMBOREE", Categories.HardGoods),
            new TransactionRule(@"HOME DEPOT", Categories.HardGoods),
            new TransactionRule(@"JC.?PENNY", Categories.HardGoods),
            new TransactionRule(@"LEVIS", Categories.HardGoods),
            new TransactionRule(@"LOWES", Categories.HardGoods),
            new TransactionRule(@"MARSHALLS", Categories.HardGoods),
            new TransactionRule(@"MONOPRICE", Categories.HardGoods),
            new TransactionRule(@"ONCE UPON A CHILD", Categories.HardGoods),
            new TransactionRule(@"OUTFITTERS", Categories.HardGoods),
            new TransactionRule(@"PERFECT PIECE", Categories.HardGoods),
            new TransactionRule(@"QUICKGIFTS", Categories.HardGoods),
            new TransactionRule(@"RUE21", Categories.HardGoods),
            new TransactionRule(@"SHOE", Categories.HardGoods),
            new TransactionRule(@"STAPLES", Categories.HardGoods),
            new TransactionRule(@"STEIN MART", Categories.HardGoods),
            new TransactionRule(@"TARGET", Categories.HardGoods),
            new TransactionRule(@"TOYS.?R.?US", Categories.HardGoods),
            new TransactionRule(@"THE LIMITED", Categories.HardGoods),
            new TransactionRule(@"THE PURPLE POLKA DOT", Categories.HardGoods),
            new TransactionRule(@"THIRTY-ONE", Categories.HardGoods),
            new TransactionRule(@"UPPABABY", Categories.HardGoods),

            // income
            new TransactionRule(@"INFUSION", Categories.Income),
            new TransactionRule(@"INTEREST", Categories.Income) { Precedence = 2 },

            // insurance
            new TransactionRule(@"STATE FARM", Categories.Insurance),

            // lunch
            new TransactionRule(@"BOJANGLES", Categories.Lunch),
            new TransactionRule(@"CHARGRILL", Categories.Lunch),
            new TransactionRule(@"CHICKFILA", Categories.Lunch),
            new TransactionRule(@"CHIPOTLE", Categories.Lunch),
            new TransactionRule(@"JIMMY JOHNS", Categories.Lunch),
            new TransactionRule(@"MOONLIGHT PIZZA", Categories.Lunch),
            new TransactionRule(@"METLIFE CAFE", Categories.Lunch),
            new TransactionRule(@"NOODLES", Categories.Lunch),
            new TransactionRule(@"RAMS HEAD DININ", Categories.Lunch),

            // medical
            new TransactionRule(@"DOCTORS EXPRESS", Categories.Medical),

            // memberships
            new TransactionRule(@"WEE PLAY", Categories.Memberships),
            new TransactionRule(@"CARE.COM", Categories.Memberships),
            new TransactionRule(@"ANNUAL FEE", Categories.Memberships),

            // personal care
            new TransactionRule(@"SALON", Categories.PersonalCare),

            // natural gas
            new TransactionRule(@"PSNC", Categories.NaturalGas, Tags.Utilities),

            // rent
            new TransactionRule(@"SCHAMBS", Categories.Rent),
            new TransactionRule { Description = @"CHECK", Debit = new ValueRule(value: 1595m), Actions = { new CategorizeAction(Categories.Rent)} },

            // restaurants
            new TransactionRule(@"CHILIS", Categories.Restaurants),
            new TransactionRule(@"BRAVOS", Categories.Restaurants),
            new TransactionRule(@"CITY BARBEQUE", Categories.Restaurants),
            new TransactionRule(@"PIZZA HUT", Categories.Restaurants),
            new TransactionRule(@"BURGERFI", Categories.Restaurants),
            new TransactionRule(@"FIREHOUSE SUBS", Categories.Restaurants),
            new TransactionRule(@"AROMA INDIAN", Categories.Restaurants),
            new TransactionRule(@"BIRYANI", Categories.Restaurants),
            new TransactionRule(@"WILD WING", Categories.Restaurants),
            new TransactionRule(@"UMSTEAD", Categories.Restaurants),
            new TransactionRule(@"STARBUCKS", Categories.Restaurants),
            new TransactionRule(@"EMPANADAS", Categories.Restaurants),
            new TransactionRule(@"DELI", Categories.Restaurants),
            new TransactionRule(@"MELLOW MUSHROOM", Categories.Restaurants),
            new TransactionRule(@"MOREHEAD", Categories.Restaurants),
            new TransactionRule(@"PG WERTH", Categories.Restaurants),
            new TransactionRule(@"GRILL", Categories.Restaurants) { Precedence = 2 },
            new TransactionRule(@"SHRIMP & CO", Categories.Restaurants),
            new TransactionRule(@"THE PRETZEL", Categories.Restaurants),
            new TransactionRule(@"FLYING BISCUIT", Categories.Restaurants),
            new TransactionRule(@"MCDONALD", Categories.Restaurants),
            new TransactionRule(@"CAROLINA ALE", Categories.Restaurants),
            new TransactionRule(@"SUBWAY", Categories.Restaurants),
            new TransactionRule(@"REGGIOS", Categories.Restaurants),
            new TransactionRule(@"CRACKER BARREL", Categories.Restaurants),

            // school
            new TransactionRule { Description = @"CHECK", Debit = new ValueRule(value: 455), Actions = { new CategorizeAction(Categories.School)} },
            new TransactionRule { Description = @"CHECK", Debit = new ValueRule(value: 1155), Actions = { new CategorizeAction(Categories.School)} },

            // transfer
            new TransactionRule(@"TRANSFER", Categories.Transfer),
            new TransactionRule(@"TRNSFR", Categories.Transfer),
            new TransactionRule(@"PAYMENT", Categories.Transfer) { Precedence = 2 },
            new TransactionRule(@"FED WIRE OUT", Categories.Transfer),
            new TransactionRule(@"SECUREDCAR", Categories.Transfer),
            //new AccountCheckTransferRule(), 

            // travel
            new TransactionRule(@"UNITED", Categories.Travel),
            new TransactionRule(@"EXPEDIA", Categories.Travel),
            new TransactionRule(@"DELTA", Categories.Travel),
            new TransactionRule(@"RAMADA INN", Categories.Travel),
            new TransactionRule(@"GATE", Categories.Travel),

            // transportation
            new TransactionRule(@"UBER", Categories.Transportation),
            new TransactionRule(@"PARKI", Categories.Transportation),

            // water
            new TransactionRule(@"TOWN.?OF.?CARY", Categories.Water, Tags.Utilities) { Precedence = 3 },
        };

        private readonly ITransactionRule[] _rules;
        private readonly Transaction[] _data;

        private readonly List<Transaction> _noRulesMatched;
        private readonly List<Tuple<Transaction, List<ITransactionRule>>>  _multipleRulesMatched;

        public RulesEngine(ITransactionRule[] rules, Transaction[] data)
        {
            _rules = rules;
            _data = data;

            _noRulesMatched = new List<Transaction>();
            _multipleRulesMatched = new List<Tuple<Transaction, List<ITransactionRule>>>();
        }

        public RulesEngine(Transaction[] data) : this(HardCodedRules, data)
        {
        }

        public List<Transaction> NoRulesMatched => _noRulesMatched;

        public List<Tuple<Transaction, List<ITransactionRule>>> MultipleRulesMatched => _multipleRulesMatched;

        public Transaction[] Execute()
        {
            for (int i = 0; i < _data.Length; i++)
            {
                var matchedRules = new List<ITransactionRule>();
                int matches = 0;
                foreach (var rule in _rules)
                {
                    if (rule.IsMatch(i, _data))
                    {
                        matchedRules.Add(rule);
                        matches++;
                    }
                }

                if (matchedRules.Count != 0)
                {
                    // execute only rules with the lowest precedence
                    int minPrecedence = matchedRules.Min(r => r.Precedence);
                    List<ITransactionRule> matchedFinalRules = matchedRules.Where(r => r.Precedence == minPrecedence).ToList();
                    foreach (var rule in matchedFinalRules)
                    {
                        rule.Exeucte(i, _data);
                    }

                    Trace.TraceInformation("Matched: " + matches + " rules, executing: " + matchedFinalRules.Count +
                                           " to data: " + _data[i]);

                    if (matchedFinalRules.Count > 1)
                    {
                        _multipleRulesMatched.Add(new Tuple<Transaction, List<ITransactionRule>>(_data[i],matchedFinalRules));
                    }
                }
                else
                {
                    Trace.TraceInformation("No rules matched data: " + _data[i]);
                    _noRulesMatched.Add(_data[i]);
                }
            }

            return _data;
        }
    }
}
