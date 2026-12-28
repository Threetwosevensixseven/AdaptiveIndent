using AdaptiveIndent.Detection;
using Xunit;

namespace AdaptiveIndent.Tests
{
    /// <summary>
    /// Fixtures are built from escaped literals rather than verbatim strings on purpose:
    /// these tests are about leading whitespace, and a verbatim block could be silently
    /// re-indented by an editor or a format-on-save rule, quietly invalidating the suite.
    /// </summary>
    public class IndentationGuesserTests
    {
        private static string Lines(params string[] lines)
        {
            return string.Join("\n", lines);
        }

        /// <summary>A conventional four-space C# file.</summary>
        [Fact]
        public void FourSpaceFile_DetectedAsFourSpaces()
        {
            string source = Lines(
                "using System;",
                "using System.Threading.Tasks;",
                "",
                "namespace Example.Billing",
                "{",
                "    public sealed class InvoiceService",
                "    {",
                "        private readonly IInvoiceRepository _repository;",
                "        private readonly ILogger _logger;",
                "",
                "        public InvoiceService(IInvoiceRepository repository, ILogger logger)",
                "        {",
                "            _repository = repository;",
                "            _logger = logger;",
                "        }",
                "",
                "        public async Task<Invoice> GetAsync(int id)",
                "        {",
                "            if (id <= 0)",
                "            {",
                "                throw new ArgumentOutOfRangeException(nameof(id));",
                "            }",
                "",
                "            var invoice = await _repository.FindAsync(id);",
                "            if (invoice == null)",
                "            {",
                "                _logger.Warn(\"No invoice {0}\", id);",
                "                return Invoice.Empty;",
                "            }",
                "",
                "            foreach (var line in invoice.Lines)",
                "            {",
                "                if (line.Amount < 0)",
                "                {",
                "                    line.Amount = 0;",
                "                }",
                "            }",
                "",
                "            return invoice;",
                "        }",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(4, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>A conventional two-space C# file.</summary>
        [Fact]
        public void TwoSpaceFile_DetectedAsTwoSpaces()
        {
            string source = Lines(
                "using System;",
                "",
                "namespace Example.Routing",
                "{",
                "  public class RouteCalculator",
                "  {",
                "    private readonly IMileageTable _table;",
                "",
                "    public RouteCalculator(IMileageTable table)",
                "    {",
                "      _table = table;",
                "    }",
                "",
                "    public decimal Calculate(Stop[] stops)",
                "    {",
                "      decimal total = 0m;",
                "      for (int i = 1; i < stops.Length; i++)",
                "      {",
                "        var leg = _table.Lookup(stops[i - 1], stops[i]);",
                "        if (leg == null)",
                "        {",
                "          continue;",
                "        }",
                "",
                "        if (leg.IsToll)",
                "        {",
                "          total += leg.Miles * 1.1m;",
                "        }",
                "        else",
                "        {",
                "          total += leg.Miles;",
                "        }",
                "      }",
                "",
                "      return total;",
                "    }",
                "  }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(2, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>Tab-indented throughout.</summary>
        [Fact]
        public void TabIndentedFile_DetectedAsTabs()
        {
            string source = Lines(
                "using System;",
                "",
                "namespace Example.Legacy",
                "{",
                "\tpublic class FuelTaxReport",
                "\t{",
                "\t\tprivate readonly string _state;",
                "",
                "\t\tpublic FuelTaxReport(string state)",
                "\t\t{",
                "\t\t\t_state = state;",
                "\t\t}",
                "",
                "\t\tpublic decimal Rate()",
                "\t\t{",
                "\t\t\tswitch (_state)",
                "\t\t\t{",
                "\t\t\t\tcase \"TX\":",
                "\t\t\t\t\treturn 0.20m;",
                "\t\t\t\tcase \"OK\":",
                "\t\t\t\t\treturn 0.19m;",
                "\t\t\t\tdefault:",
                "\t\t\t\t\treturn 0m;",
                "\t\t\t}",
                "\t\t}",
                "\t}",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Tabs, guess.Style);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>Parameters aligned to an open parenthesis sit at arbitrary columns. Judging by absolute indent widths misreads this file; step deltas do not.</summary>
        [Fact]
        public void AlignedContinuations_DoNotDefeatFourSpaces()
        {
            string source = Lines(
                "using System;",
                "",
                "namespace Example.Api",
                "{",
                "    public class QuoteController",
                "    {",
                "        public QuoteResult Build(string origin,",
                "                                 string destination,",
                "                                 decimal weight,",
                "                                 bool expedited)",
                "        {",
                "            var result = new QuoteResult(origin,",
                "                                         destination,",
                "                                         weight);",
                "",
                "            var total = Compute(weight) +",
                "                        Surcharge(expedited) +",
                "                        FuelAdjustment();",
                "",
                "            if (total > 0 &&",
                "                expedited &&",
                "                weight < 40000m)",
                "            {",
                "                result.Apply(total);",
                "            }",
                "",
                "            return result;",
                "        }",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(4, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>/// blocks add indented lines that are not code structure.</summary>
        [Fact]
        public void XmlDocComments_DoNotDefeatTwoSpaces()
        {
            string source = Lines(
                "using System;",
                "",
                "namespace Example.Contracts",
                "{",
                "  /// <summary>",
                "  /// Represents a single freight stop.",
                "  /// </summary>",
                "  public class Stop",
                "  {",
                "    /// <summary>Gets the city name.</summary>",
                "    public string City { get; set; }",
                "",
                "    /// <summary>",
                "    /// Formats the stop.",
                "    /// </summary>",
                "    /// <param name=\"upper\">Whether to upper-case.</param>",
                "    public string Format(bool upper)",
                "    {",
                "      if (upper)",
                "      {",
                "        return City.ToUpperInvariant();",
                "      }",
                "",
                "      return City;",
                "    }",
                "  }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(2, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>Mostly four-space with a two-space block pasted in: the majority wins, which is the whole point for a mixed codebase.</summary>
        [Fact]
        public void MixedFile_FollowsTheMajority()
        {
            string source = Lines(
                "using System;",
                "",
                "namespace Example.Mixed",
                "{",
                "    public class Importer",
                "    {",
                "        public void Run()",
                "        {",
                "            var rows = Load();",
                "            foreach (var row in rows)",
                "            {",
                "                Process(row);",
                "            }",
                "        }",
                "",
                "        public void Process(Row row)",
                "        {",
                "            if (row == null)",
                "            {",
                "                return;",
                "            }",
                "",
                "            Save(row);",
                "        }",
                "",
                "        // pasted from another codebase",
                "        public void Legacy()",
                "        {",
                "          var x = 1;",
                "          if (x > 0)",
                "          {",
                "            Console.WriteLine(x);",
                "          }",
                "        }",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(4, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        [Fact]
        public void EightSpaceFile_DetectedAsEightSpaces()
        {
            string source = Lines(
                "namespace P",
                "{",
                "        public class Deep",
                "        {",
                "                public void M()",
                "                {",
                "                        var x = 1;",
                "                        if (x > 0)",
                "                        {",
                "                                Console.WriteLine(x);",
                "                        }",
                "                }",
                "        }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(8, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>Odd widths are real in old code.</summary>
        [Fact]
        public void ThreeSpaceFile_DetectedAsThreeSpaces()
        {
            string source = Lines(
                "namespace P",
                "{",
                "   public class Odd",
                "   {",
                "      public void M()",
                "      {",
                "         var x = 1;",
                "         if (x > 0)",
                "         {",
                "            Console.WriteLine(x);",
                "         }",
                "      }",
                "   }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(3, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>The body of a @"..." literal is not code indentation.</summary>
        [Fact]
        public void VerbatimStringContent_DoesNotDefeatFourSpaces()
        {
            string source = Lines(
                "using System;",
                "",
                "namespace Example.Templates",
                "{",
                "    public static class Email",
                "    {",
                "        public const string Body = @\"Dear customer,",
                "  Your invoice is attached.",
                "  Please remit within 30 days.",
                "Thanks,",
                "Example Corp\";",
                "",
                "        public static string Render(string name)",
                "        {",
                "            return Body.Replace(\"customer\", name);",
                "        }",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(4, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>Tabs to indent, spaces to align: still a tab file.</summary>
        [Fact]
        public void TabsWithSpaceAlignment_DetectedAsTabs()
        {
            string source = Lines(
                "namespace P",
                "{",
                "\tpublic class M",
                "\t{",
                "\t\tpublic void Call(string a,",
                "\t\t                 string b)",
                "\t\t{",
                "\t\t\tConsole.WriteLine(a + b);",
                "\t\t}",
                "\t}",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Tabs, guess.Style);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        [Fact]
        public void DoubleIndentsInsideSwitch_StayTwoSpaces()
        {
            string source = Lines(
                "namespace P",
                "{",
                "  public class S",
                "  {",
                "    public int M(int x)",
                "    {",
                "      switch (x)",
                "      {",
                "        case 1:",
                "          return 10;",
                "        case 2:",
                "          return 20;",
                "        default:",
                "          return 0;",
                "      }",
                "    }",
                "",
                "    public void N()",
                "    {",
                "      if (true)",
                "      {",
                "        while (true)",
                "        {",
                "          for (int i = 0; i < 10; i++)",
                "          {",
                "            Console.WriteLine(i);",
                "          }",
                "        }",
                "      }",
                "    }",
                "  }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(2, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        [Fact]
        public void CrlfLineEndings_AreHandled()
        {
            string source = Lines(
                "namespace P\r",
                "{\r",
                "    public class A\r",
                "    {\r",
                "        public void M()\r",
                "        {\r",
                "            var x = 1;\r",
                "        }\r",
                "    }\r",
                "}\r"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(4, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        [Fact]
        public void FourSpaceCommentHeader_DoesNotOverrideTwoSpaceBody()
        {
            string source = Lines(
                "// Copyright (c) Example Corp",
                "//     Licensed under the terms of the",
                "//     Example Corp internal source license.",
                "//     All rights reserved.",
                "//     See LICENSE.txt in the repository root.",
                "",
                "namespace P",
                "{",
                "  public class A",
                "  {",
                "    public void M()",
                "    {",
                "      var x = 1;",
                "      if (x > 0)",
                "      {",
                "        Console.WriteLine(x);",
                "      }",
                "    }",
                "  }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(2, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        [Fact]
        public void LinqContinuationsAndAttributes_StayFourSpaces()
        {
            string source = Lines(
                "namespace P",
                "{",
                "    [ApiController]",
                "    [Route(\"api/[controller]\")]",
                "    public class RatesController : ControllerBase",
                "    {",
                "        [HttpGet]",
                "        [ProducesResponseType(200)]",
                "        public IActionResult Get()",
                "        {",
                "            var q = from r in _rates",
                "                    where r.Active",
                "                    orderby r.Effective descending",
                "                    select r;",
                "",
                "            var top = q",
                "                .Take(10)",
                "                .ToList();",
                "",
                "            return Ok(top);",
                "        }",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Spaces, guess.Style);
            Assert.Equal(4, guess.IndentSize);
            Assert.True(guess.Confidence >= 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>Nothing to measure.</summary>
        [Fact]
        public void FileWithNoIndentation_IsInconclusive()
        {
            string source = Lines(
                "using System;",
                "public class A { }",
                "public class B { }"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Unknown, guess.Style);
            Assert.False(guess.IsConclusive);
        }

        [Fact]
        public void EmptyFile_IsInconclusive()
        {
            string source = Lines(
                "",
                "",
                "   ",
                "\t",
                ""
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Unknown, guess.Style);
            Assert.False(guess.IsConclusive);
        }

        /// <summary>A file with no convention of its own must not get one invented.</summary>
        [Fact]
        public void EvenSplitOfTabsAndSpaces_IsInconclusive()
        {
            string source = Lines(
                "namespace P",
                "{",
                "\tpublic class A",
                "\t{",
                "\t\tpublic void M()",
                "\t\t{",
                "\t\t\tvar x = 1;",
                "\t\t}",
                "\t}",
                "    public class B",
                "    {",
                "        public void M()",
                "        {",
                "            var y = 2;",
                "        }",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Unknown, guess.Style);
            Assert.False(guess.IsConclusive);
        }

        /// <summary>A one-column indent matches alignment noise too readily to be trusted.</summary>
        [Fact]
        public void SingleSpaceIndentation_IsInconclusive()
        {
            string source = Lines(
                "namespace P",
                "{",
                " public class A",
                " {",
                "  public void M()",
                "  {",
                "   var x = 1;",
                "  }",
                " }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.Equal(IndentStyle.Unknown, guess.Style);
            Assert.False(guess.IsConclusive);
        }

        /// <summary>
        /// Evenly split evidence must not be reported as a confident answer, so the caller's
        /// minimum-confidence setting filters it out and the global settings stand.
        /// </summary>
        [Fact]
        public void AmbiguousFile_ScoresBelowTheDefaultThreshold()
        {
            string source = Lines(
                "namespace P",
                "{",
                "  public class A",
                "  {",
                "    public void M()",
                "    {",
                "        var x = 1;",
                "            var y = 2;",
                "    }",
                "  }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.True(guess.Confidence < 0.6d, "confidence was " + guess.Confidence);
        }

        /// <summary>
        /// A stub with a single step inward is not evidence of a house style, so it is
        /// damped below the threshold rather than reported with false certainty.
        /// </summary>
        [Fact]
        public void StubFile_ScoresBelowTheDefaultThreshold()
        {
            string source = Lines(
                "namespace P",
                "{",
                "    public class A",
                "    {",
                "    }",
                "}"
            );

            IndentationGuess guess = IndentationGuesser.GuessFromText(source);

            Assert.True(guess.Confidence < 0.6d, "confidence was " + guess.Confidence);
        }

        [Fact]
        public void ScanLimit_StopsReadingEarly()
        {
            string[] lines = new string[500];
            lines[0] = "class A";
            lines[1] = "{";

            // First 50 lines step by two, the rest by four. Limiting the scan to the head
            // of the file must therefore yield two.
            for (int i = 2; i < 50; i++)
            {
                lines[i] = (i % 2 == 0) ? "  a();" : "    b();";
            }

            for (int i = 50; i < lines.Length; i++)
            {
                lines[i] = (i % 2 == 0) ? "    c();" : "        d();";
            }

            IndentationGuess limited = IndentationGuesser.GuessFromText(Lines(lines), 50);
            IndentationGuess full = IndentationGuesser.GuessFromText(Lines(lines));

            Assert.Equal(2, limited.IndentSize);
            Assert.Equal(4, full.IndentSize);
        }

        [Theory]
        [InlineData("", 0, 0, false)]
        [InlineData("   ", 0, 0, false)]
        [InlineData("code", 0, 0, true)]
        [InlineData("    code", 4, 0, true)]
        [InlineData("\t\tcode", 0, 2, true)]
        [InlineData("\t  code", 2, 1, true)]
        public void Measure_ReadsLeadingWhitespace(string line, int spaces, int tabs, bool hasContent)
        {
            LineIndent indent = LineIndent.Measure(line);

            Assert.Equal(hasContent, indent.HasContent);

            if (hasContent)
            {
                Assert.Equal(spaces, indent.Spaces);
                Assert.Equal(tabs, indent.Tabs);
            }
        }
    }
}
