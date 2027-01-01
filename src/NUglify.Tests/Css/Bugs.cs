// AtRules.cs
//
// Copyright 2010 Microsoft Corporation
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.Diagnostics;
using System.Linq;
using NUglify.Css;
using NUglify.Tests.Css.Common;
using NUnit.Framework;

namespace NUglify.Tests.Css
{
    /// <summary>
    /// Summary description for AtRules
    /// </summary>
    [TestFixture]
    public class Bugs
    {
        [Test]
        public void Bug33()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug56()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug74()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug181()
        {
	        var uglifyResult = Uglify.Css("p { color: red; }", new CssSettings { Indent = "   ", OutputMode = OutputMode.MultipleLines });
	        Assert.That(uglifyResult.Code, Is.EqualTo("p\n{\n   color: #f00\n}"));
        }

        [Test]
        public void Bug250()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug270()
        {
	        TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug280()
        {
            Assert.That(Uglify.Css(":is(.container) :is(.bold) { font-weight: bold; }").Code, Is.EqualTo(":is(.container) :is(.bold){font-weight:bold}"));

            Assert.That(Uglify.Css(":is(.container):is(.bold) { font-weight: bold; }").Code, Is.EqualTo(":is(.container):is(.bold){font-weight:bold}"));

            Assert.That(Uglify.Css(".container :is(.bold) { font-weight: bold; }").Code, Is.EqualTo(".container :is(.bold){font-weight:bold}"));

            // Assert whether extra unnecessary spaces around parentheses are removed:
            Assert.That(Uglify.Css(":is(.container ) :is(.bold ) { font-weight: bold; }").Code, Is.EqualTo(":is(.container) :is(.bold){font-weight:bold}"));

            // Assert a more extensive scenario:
            Assert.That(Uglify.Css(@"body {
    font-family: 'Franklin Gothic Medium', 'Arial Narrow', Arial, sans-serif;
}

:root {
    --blue: 'blue';
    --five: 5px;
    --width: 100px;
    --half-width: calc(var(--width) / 2);
    --half-width-with-indent: calc(var(--half-width) + 16px);
    --half-width-with-indent: calc(10% + var(--half-width) + 16px);
}

.margin {
    margin: calc(2 * var(--five));
    padding: var(--half-width-with-indent);
}


:is(.container) :is(.bold) {
    font-weight: bold;
}
:is(.container) :where(.bold) {
    grid-template-areas: 'myArea myArea myArea myArea myArea';
}
div :is(.test),
div:is(.test) {
    color: var(--blue);
}
").Code, Is.EqualTo("body{font-family:'Franklin Gothic Medium','Arial Narrow',Arial,sans-serif}:root{--blue:'blue';--five:5px;--width:100px;--half-width:calc(var(--width) / 2);--half-width-with-indent:calc(var(--half-width) + 16px);--half-width-with-indent:calc(10% + var(--half-width) + 16px)}.margin{margin:calc(2*var(--five));padding:var(--half-width-with-indent)}:is(.container) :is(.bold){font-weight:bold}:is(.container) :where(.bold){grid-template-areas:'myArea myArea myArea myArea myArea'}div :is(.test),div:is(.test){color:var(--blue)}"));
        }

        [Test]
        public void Bug302()
        {
	        Assert.That(Uglify.Css(@"
p {
	background-color: var(--_flumo-grid-secondary-border-color) !important;
}").Code, Is.EqualTo("p{background-color:var(--_flumo-grid-secondary-border-color)!important}"));
        }

        [Test]
        public void Bug309()
        {
	        Assert.That(Uglify.Css(@"
body
{
	border-top-width: 0.5vmax;
	--custom-property: 0px; 
}").Code, Is.EqualTo("body{border-top-width:.5vmax;--custom-property:0px}"));
        }


        [Test]
        public void Bug331()
        {
	        TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug412()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug415()
        {
            var uglifyResult = Uglify.Css(@"
.test-class {
    max-height: 70dvh;
    overflow-y: hidden;
}");

            Assert.That(uglifyResult.Code, Is.EqualTo(".test-class{max-height:70dvh;overflow-y:hidden}"));
            Assert.That(uglifyResult.HasErrors, Is.False);
        }

        [Test]
        public void Bug317()
        {
	        Assert.That(Uglify.Css(@"
body
{
	border: none;
	border-top: none;
	border-right: none;
	border-bottom: none;
	border-left: none;
	outline: none;
}").Code, Is.EqualTo("body{border:0;border-top:0;border-right:0;border-bottom:0;border-left:0;outline:0}"));
        }

        [Test]
        public void Bug343()
        {
            Assert.That(Uglify.Css(@"
body
{
	border: 0 none;
	border: 0 none #f00;
}").Code, Is.EqualTo("body{border:0 none;border:0 none #f00}"));
        }


        [TestCase("a{outline:none}@media (hover:none){a{margin:0}}", "a{outline:0}@media(hover:none){a{margin:0}}")]
        [TestCase("a{border:1px solid red}@media (hover:none) and (pointer:none){a{margin:0}}", "a{border:1px solid #f00}@media(hover:none) and (pointer:none){a{margin:0}}")]
        [TestCase("a{border:none!important}@media (forced-colors:none){a{border:none}}", "a{border:0!important}@media(forced-colors:none){a{border:0}}")]
        [TestCase("a{border:none;@media (hover:none){outline:none}}", "a{border:0;@media(hover:none){outline:0}}")]
        [TestCase("a{border-bottom:1px solid #eee}@media (hover:none){a{margin:0}}", "a{border-bottom:1px solid #eee}@media(hover:none){a{margin:0}}")]
        [TestCase("a{border-top:none}@media (hover:NONE){a{margin:0}}", "a{border-top:0}@media(hover:NONE){a{margin:0}}")]
        [TestCase("@supports (border:none){@media (hover:none){a{margin:0}}}", "@supports(border:0){@media(hover:none){a{margin:0}}}")]
        [TestCase("a{@media (hover:hover){outline:none}@media (hover:none){margin:0}}", "a{@media(hover:hover){outline:0}@media(hover:none){margin:0}}")]
        public void NoneInMediaQueryIsKeptAfterBorderOrOutline(string source, string expected)
        {
            AssertMinified(source, expected);
        }

        [TestCase("a{border:none 1px}", "a{border:none 1px}")]
        [TestCase("a{border:none 0}", "a{border:none 0}")]
        [TestCase("a{border:none 0px}", "a{border:none 0}")]
        [TestCase("a{border:none medium}", "a{border:none medium}")]
        [TestCase("a{border:none red}", "a{border:none #f00}")]
        [TestCase("a{outline:none 2px}", "a{outline:none 2px}")]
        [TestCase("@supports (border:none 1px){a{margin:0}}", "@supports(border:none 1px){a{margin:0}}")]
        [TestCase("@supports (border:none){a{margin:0}}", "@supports(border:0){a{margin:0}}")]
        [TestCase("a{border:none !important}", "a{border:0!important}")]
        [TestCase("a{border:none /*! keep */}", "a{border:0\n/*! keep */\n}")]
        public void NoneIsOnlyReducedWhenSoleValueTerm(string source, string expected)
        {
            AssertMinified(source, expected);
        }

        [Test]
        public void NoneReductionInDeclarationListRespectsSoleTerm()
        {
            var settings = new CssSettings { CssType = CssType.DeclarationList };
            var sole = Uglify.Css("border: none", settings);
            Assert.That(sole.HasErrors, Is.False);
            Assert.That(sole.Code, Is.EqualTo("border:0"));

            var multi = Uglify.Css("border: none 1px", settings);
            Assert.That(multi.HasErrors, Is.False);
            Assert.That(multi.Code, Is.EqualTo("border:none 1px"));
        }

        [Test]
        public void DeclarationFlagsAreResetAfterEarlyReturnOrError()
        {
            // Malformed border declaration must still clear parsingNoneReducibleProperty
            var badBorder = Uglify.Css("a{border:;}@media (hover:none){a{margin:0}}");
            Assert.That(badBorder.HasErrors, Is.True);
            Assert.That(badBorder.Code, Is.EqualTo("a{}@media(hover:none){a{margin:0}}"));

            // Valueless custom property must still reset parsingZeroReducibleProperty
            AssertMinified("a{--x:;}@media (min-width:0px){a{margin:0}}", "a{--x:}@media(min-width:0){a{margin:0}}");

            // Malformed flex declaration must still reset parsingZeroReducibleProperty
            var badFlex = Uglify.Css("a{flex:;}@media (min-width:0px){a{margin:0}}");
            Assert.That(badFlex.HasErrors, Is.True);
            Assert.That(badFlex.Code, Is.EqualTo("a{}@media(min-width:0){a{margin:0}}"));

            // Custom property trailing value after bang must keep zero units
            var customBang = Uglify.Css("a{--x:0px !ie 0px}");
            Assert.That(customBang.Code, Is.EqualTo("a{--x:0px!ie 0px}"));
        }

        [Test]
        public void ReusedCssParserResetsDeclarationFlagsAcrossParses()
        {
            var parser = new CssParser();
            var errors = new System.Collections.Generic.List<UglifyError>();
            parser.CssError += (sender, args) => errors.Add(args.Error);

            // parsingNoneReducibleProperty must not leak across Parse() calls
            Assert.That(parser.Parse("a{border:none}"), Is.EqualTo("a{border:0}"));
            Assert.That(parser.Parse("@media (hover:none){a{margin:0}}"), Is.EqualTo("@media(hover:none){a{margin:0}}"));
            Assert.That(parser.Parse("@import url(a.css) (hover:none);"), Is.EqualTo("@import url(a.css)(hover:none);"));
            Assert.That(errors, Is.Empty);

            // parsingZeroReducibleProperty must not leak across Parse() calls after valueless custom property
            Assert.That(parser.Parse("a{--x:}"), Is.EqualTo("a{--x:}"));
            Assert.That(parser.Parse("@media (min-width:0px){a{margin:0}}"), Is.EqualTo("@media(min-width:0){a{margin:0}}"));
            Assert.That(errors, Is.Empty);

            // m_parsingColorValue must not leak across Parse() calls after a depth-exceeded exception
            var deepColor = "a{color:" + string.Concat(Enumerable.Repeat("f(", 500)) + "1" + new string(')', 500) + "}";
            parser.Parse(deepColor);
            Assert.That(errors.Any(e => e.ErrorNumber == (int)CssErrorCode.NestingDepthExceeded), Is.True);

            errors.Clear();
            Assert.That(parser.Parse("a{animation-name:red}"), Is.EqualTo("a{animation-name:red}"));
            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void Bug366()
        {
	        Assert.That(Uglify.Css(@"
#thisisanid :nth-child(1 of ul.firstclass ~ ul:not(.secondclass)) {
  background: #ff0000;
}
").Code, Is.EqualTo("#thisisanid :nth-child(1 of ul.firstclass~ul:not(.secondclass)){background:#f00}"));
        }


        [Test]
        public void Bug379()
        {
	        Assert.That(Uglify.Css(@"
.\!inline-flex {
    display: inline-flex!important
}
").Code, Is.EqualTo(".\\!inline-flex{display:inline-flex!important}"));
        }

        [Test]
        public void Bug384()
        {
            var uglifyResult = Uglify.Css("grid-template-rows: 0fr 0px 0% 0em;",
                new CssSettings { CssType = CssType.DeclarationList });
            Assert.That(uglifyResult.HasErrors, Is.False);
            Assert.That(uglifyResult.Code, Is.EqualTo("grid-template-rows:0fr 0 0% 0"));
        }

        [Test]
        public void Bug384_FullStyleSheet()
        {
            var uglifyResult = Uglify.Css(".x{grid-template-rows: 0fr 0px 0% 0em;}");
            Assert.That(uglifyResult.HasErrors, Is.False);
            Assert.That(uglifyResult.Code, Is.EqualTo(".x{grid-template-rows:0fr 0 0% 0}"));
        }
        
        [Test]
        public void Bug407()
        {
            //End statement semicolon is optional
            Assert.That(Uglify.Css(@"
*, ::before, ::after {
	--tw-contain-paint:  ;
	--tw-contain-style:
}").HasErrors, Is.False);
        }

        [Test]
        public void Bug401()
        {
            AssertMinified(@"@supports selector(:has(*)) {
	.VentaRapida {
		position: absolute;
	}
}",
                "@supports selector(:has(*)){.VentaRapida{position:absolute}}");
        }

        [Test]
        public void Bug400()
        {
            AssertMinified(
                ".test { grid-template-rows: [header-start] auto [header-end main-start] minmax(auto,1fr) [main-end footer-start] auto [footer-end]; }",
                ".test{grid-template-rows:[header-start] auto [header-end main-start] minmax(auto,1fr) [main-end footer-start] auto [footer-end]}");
        }

        [Test]
        public void Bug424()
        {
            var uglifyResult = Uglify.Css(@"h1 {
                font-size: clamp(1.3rem, 1.4rem + 0.3vw, 1.7rem); }");

            //TestHelper.Instance.RunTest();  //this don't check if HasErrors is true or false! Doing manually
            Assert.That(uglifyResult.Code, Is.EqualTo("h1{font-size:clamp(1.3rem,1.4rem + .3vw,1.7rem)}"));
            Assert.That(uglifyResult.HasErrors, Is.False);
        }

        [Test]
        public void Bug439()
        {
            var src = @"
@media (width < 250px) or (height < 500px)
{
    body
    {
        color: red;
    }
}
";

            AssertMinified(src, "@media(width<250px) or (height<500px){body{color:#f00}}");
        }

        [Test]
        public void Bug439MediaQueryRangeGreaterOrEqual()
        {
            AssertMinified("@media (width >= 600px) { body { color: red; } }",
                "@media(width>=600px){body{color:#f00}}");
        }

        [Test]
        public void Bug439MediaQueryRangeEquals()
        {
            AssertMinified("@media (width = 600px) { body { color: red; } }",
                "@media(width=600px){body{color:#f00}}");
        }

        [Test]
        public void Bug439MediaQueryRangeDoubleSided()
        {
            AssertMinified("@media (400px <= width <= 700px) { body { color: red; } }",
                "@media(400px<=width<=700px){body{color:#f00}}");
        }

        [Test]
        public void Bug439MediaQueryRangeWithMediaTypeAnd()
        {
            AssertMinified("@media screen and (width > 100px) { body { color: red; } }",
                "@media screen and (width>100px){body{color:#f00}}");
        }

        [Test]
        public void Bug475NestedCompoundSelectorList()
        {
            AssertMinified(@"
.has-horizontal-scroll {
    th.is-frozen, td.is-frozen {
        background: white;
        position: sticky;
    }
}",
                ".has-horizontal-scroll{th.is-frozen,td.is-frozen{background:#fff;position:sticky}}");
        }

        [Test]
        public void Bug476NestedTypeAttributeSelector()
        {
            AssertMinified(@"
.devtoolbar {
    position: fixed;
    bottom: 0;

    select[data-role=environnementselector] {
        width: 200px;
    }
}",
                ".devtoolbar{position:fixed;bottom:0;select[data-role=environnementselector]{width:200px}}");
        }

        [Test]
        public void NestedTypeSelectorWithNotPseudoClass()
        {
            AssertMinified(@"
.pagination {
    margin: 0px;
    padding: 5px;

    li:not(.active) {
        scale: 0.85;
    }
}",
                ".pagination{margin:0;padding:5px;li:not(.active){scale:.85}}");
        }

        [Test]
        public void SassSourceDirectiveCommentDoesNotBacktrackCatastrophically()
        {
            // Warm up JIT
            Uglify.Css("/* line 1, style.scss */ a{b:c}");

            long Measure(string input)
            {
                var sw = Stopwatch.StartNew();
                var result = Uglify.Css(input);
                sw.Stop();
                Assert.That(result.HasErrors, Is.False,
                    () => "Uglify errors:\n" + string.Join("\n", result.Errors));
                Assert.That(result.Code, Is.EqualTo("a{b:c}"));
                return sw.ElapsedMilliseconds;
            }

            var t1000 = Measure("/* line 1," + new string(' ', 1000) + "x*/ a{b:c}");
            var t2000 = Measure("/* line 1," + new string(' ', 2000) + "x*/ a{b:c}");
            var t4000 = Measure("/* line 1," + new string(' ', 4000) + "x*/ a{b:c}");
            var t20000 = Measure("/* line 1," + new string(' ', 20000) + "x*/ a{b:c}");
            var tPathSpaces = Measure("/* line 1, a" + new string(' ', 20000) + "x*/ a{b:c}");
            var tBlankPath = Measure("/* line 1," + new string(' ', 20000) + "*/ a{b:c}");
            var tValidLarge = Measure("/* line 1, a" + new string(' ', 20000) + "*/ a{b:c}");
            var tSourceBlock = Measure("/*/#SOURCE 1 1" + new string(' ', 20000) + "*x*/ a{b:c}");
            var tSourceMultiline = Measure("/*/#SOURCE 1 1 a\n" + new string(' ', 20000) + "*x*/ a{b:c}");
            var tSourceLine = Measure("///#SOURCE 1 1" + new string(' ', 20000) + "*\na{b:c}");

            TestContext.Out.WriteLine(
                $"N=1000: {t1000} ms, N=2000: {t2000} ms, N=4000: {t4000} ms, N=20000: {t20000} ms, " +
                $"pathSpaces: {tPathSpaces} ms, blank: {tBlankPath} ms, validLarge: {tValidLarge} ms, " +
                $"sourceBlock: {tSourceBlock} ms, sourceMultiline: {tSourceMultiline} ms, sourceLine: {tSourceLine} ms");

            Assert.That(t4000, Is.LessThan(500));
            Assert.That(t20000, Is.LessThan(500));
            Assert.That(tPathSpaces, Is.LessThan(500));
            Assert.That(tBlankPath, Is.LessThan(500));
            Assert.That(tValidLarge, Is.LessThan(500));
            Assert.That(tSourceBlock, Is.LessThan(500));
            Assert.That(tSourceMultiline, Is.LessThan(500));
            Assert.That(tSourceLine, Is.LessThan(500));
        }

        [Test]
        public void SassAndSourceDirectivesPreserveContextSemantics()
        {
            // Valid SASS source directive updates error file and line context
            var sassResult = Uglify.Css("/* line 42, styles/theme.scss */\nbody { color: #12345; }");
            Assert.That(sassResult.HasErrors, Is.True);
            Assert.That(sassResult.Errors[0].File, Is.EqualTo("styles/theme.scss"));
            Assert.That(sassResult.Errors[0].StartLine, Is.EqualTo(42));

            // SASS directive with extra whitespace and spaces inside path
            var spacedPathResult = Uglify.Css("/*   line   17,   C:\\my folder\\app.scss   */\nbody { color: #12345; }");
            Assert.That(spacedPathResult.HasErrors, Is.True);
            Assert.That(spacedPathResult.Errors[0].File, Is.EqualTo(@"C:\my folder\app.scss"));
            Assert.That(spacedPathResult.Errors[0].StartLine, Is.EqualTo(17));

            // Single-character path
            var singleCharResult = Uglify.Css("/* line 5, x */\nbody { color: #12345; }");
            Assert.That(singleCharResult.HasErrors, Is.True);
            Assert.That(singleCharResult.Errors[0].File, Is.EqualTo("x"));
            Assert.That(singleCharResult.Errors[0].StartLine, Is.EqualTo(5));

            // Invalid SASS directives must not alter context
            foreach (var invalidComment in new[]
            {
                "/* line 42, styles/theme.scss*/",
                "/* line 42,styles/theme.scss */",
                "/* line 42, styles/*theme.scss */",
                "/* line 42,    */",
                "/* LINE 42, styles/theme.scss */",
                "/* line 99999999999999999999, styles/theme.scss */"
            })
            {
                var invalidResult = Uglify.Css(invalidComment + "\nbody { color: #12345; }");
                Assert.That(invalidResult.HasErrors, Is.True, invalidComment);
                Assert.That(invalidResult.Errors[0].File, Is.EqualTo("input"), invalidComment);
                Assert.That(invalidResult.Errors[0].StartLine, Is.EqualTo(2), invalidComment);
            }

            // Invalid #SOURCE directives must not alter context
            foreach (var invalidSource in new[]
            {
                "/*/#SOURCE 10 3 foo*bar.css */",
                "/*/#SOURCE 10 3    */",
                "///#SOURCE 10 3 foo*bar.css"
            })
            {
                var invalidResult = Uglify.Css(invalidSource + "\nbody { color: #12345; }");
                Assert.That(invalidResult.HasErrors, Is.True, invalidSource);
                Assert.That(invalidResult.Errors[0].File, Is.EqualTo("input"), invalidSource);
                Assert.That(invalidResult.Errors[0].StartLine, Is.EqualTo(2), invalidSource);
            }

            // Valid /*/#SOURCE ... */ block directive
            var blockSource = Uglify.Css("/*/#SOURCE 10 3 foo/bar.css */\nbody { color: #12345; }");
            Assert.That(blockSource.HasErrors, Is.True);
            Assert.That(blockSource.Errors[0].File, Is.EqualTo("foo/bar.css"));
            Assert.That(blockSource.Errors[0].StartLine, Is.EqualTo(10));

            // Valid multiline /*/#SOURCE ... */ block directive
            var multilineSource = Uglify.Css("/*/#SOURCE 12 1 foo/multi.css\nextra info */\nbody { color: #12345; }");
            Assert.That(multilineSource.HasErrors, Is.True);
            Assert.That(multilineSource.Errors[0].File, Is.EqualTo("foo/multi.css"));
            Assert.That(multilineSource.Errors[0].StartLine, Is.EqualTo(12));

            // Valid ///#SOURCE ... single-line directive
            var lineSource = Uglify.Css("///#SOURCE 20 5 baz/qux.css\nbody { color: #12345; }");
            Assert.That(lineSource.HasErrors, Is.True);
            Assert.That(lineSource.Errors[0].File, Is.EqualTo("baz/qux.css"));
            Assert.That(lineSource.Errors[0].StartLine, Is.EqualTo(20));
        }

        [Test]
        public void DeeplyNestedCssFunctionsDoNotStackOverflow()
        {
            const int depth = 20000;
            var cases = new[]
            {
                // Generic function calls (advisory PoC)
                "a{b:" + string.Concat(Enumerable.Repeat("f(", depth)) + "1" + new string(')', depth) + "}",
                // Larger generic function calls (N=100000)
                "a{b:" + string.Concat(Enumerable.Repeat("f(", 100000)) + "1" + new string(')', 100000) + "}",
                // Nested math functions
                "a{b:" + string.Concat(Enumerable.Repeat("calc(", depth)) + "1px" + new string(')', depth) + "}",
                // Nested parenthesized terms
                "a{b:" + new string('(', depth) + "1" + new string(')', depth) + "}",
                // Nested parenthesized sums inside calc()
                "a{b:calc(" + new string('(', depth) + "1px" + new string(')', depth) + ")}",
                // Nested selector pseudo-classes
                string.Concat(Enumerable.Repeat(":is(", depth)) + "a" + new string(')', depth) + "{b:c}",
                // Nested functional pseudo-classes via ParseExpression -> ParseSelector
                string.Concat(Enumerable.Repeat(":nth-child(2n of ", depth)) + "a" + new string(')', depth) + "{b:c}",
                // Nested CSS rules
                "a{" + string.Concat(Enumerable.Repeat("&{", depth)) + "b:c" + new string('}', depth) + "}",
                // Nested @media grouping at-rules
                string.Concat(Enumerable.Repeat("@media all{", depth)) + "a{b:c}" + new string('}', depth),
                // Nested @layer grouping at-rules
                string.Concat(Enumerable.Repeat("@layer{", depth)) + "a{b:c}" + new string('}', depth),
                // Nested @supports conditions
                "@supports " + new string('(', depth) + "display:block" + new string(')', depth) + "{a{b:c}}",
                // Nested @supports blocks
                string.Concat(Enumerable.Repeat("@supports (display:block){", depth)) + "a{b:c}" + new string('}', depth),
                // Nested progid expressions
                "a{filter:" + string.Concat(Enumerable.Repeat("progid:a(x=", depth)) + "1" + new string(')', depth) + "}",
            };

            foreach (var css in cases)
            {
                var result = Uglify.Css(css);
                Assert.That(result.HasErrors, Is.True);
                Assert.That(result.Errors.Any(e => e.ErrorNumber == (int)CssErrorCode.NestingDepthExceeded), Is.True,
                    () => "Expected NestingDepthExceeded error, got: " + string.Join("; ", result.Errors));
            }
        }

        [Test]
        public void ModerateCssNestingStillSucceedsAndParserRecoversAfterDepthError()
        {
            const int safeDepth = 100;
            var nestedFunc = "a{b:" + string.Concat(Enumerable.Repeat("f(", safeDepth)) + "1" + new string(')', safeDepth) + "}";
            AssertMinified(nestedFunc, nestedFunc);

            var nestedCalc = "a{b:" + string.Concat(Enumerable.Repeat("calc(", 50)) + "1px" + new string(')', 50) + "}";
            AssertMinified(nestedCalc, nestedCalc);

            // Reusing the same CssParser instance after hitting max nesting depth must cleanly parse subsequent CSS
            var parser = new CssParser();
            var errors = new System.Collections.Generic.List<UglifyError>();
            parser.CssError += (sender, args) => errors.Add(args.Error);

            var tooDeep = "a{b:" + string.Concat(Enumerable.Repeat("f(", 500)) + "1" + new string(')', 500) + "}";
            parser.Parse(tooDeep);
            Assert.That(errors.Any(e => e.ErrorNumber == (int)CssErrorCode.NestingDepthExceeded), Is.True);

            errors.Clear();
            var recovered = parser.Parse("body { color: red; }");
            Assert.That(errors, Is.Empty);
            Assert.That(recovered, Is.EqualTo("body{color:#f00}"));
        }

        [Test]
        public void ConfigurableCssMaxNestingDepthIsRespected()
        {
            var nested50 = "a{b:" + string.Concat(Enumerable.Repeat("f(", 50)) + "1" + new string(')', 50) + "}";
            var restricted = Uglify.Css(nested50, new CssSettings { MaxNestingDepth = 20 });
            Assert.That(restricted.HasErrors, Is.True);
            Assert.That(restricted.Errors.Any(e => e.ErrorNumber == (int)CssErrorCode.NestingDepthExceeded), Is.True);

            var nested300 = "a{b:" + string.Concat(Enumerable.Repeat("f(", 300)) + "1" + new string(')', 300) + "}";
            Assert.That(Uglify.Css(nested300).HasErrors, Is.True);
            var raised = Uglify.Css(nested300, new CssSettings { MaxNestingDepth = 350 });
            Assert.That(raised.HasErrors, Is.False,
                () => "Unexpected CSS errors: " + string.Join("; ", raised.Errors));
            Assert.That(raised.Code, Is.EqualTo(nested300));

            // Non-positive value falls back to default (256)
            var fallback = Uglify.Css(nested300, new CssSettings { MaxNestingDepth = 0 });
            Assert.That(fallback.HasErrors, Is.True);
            Assert.That(fallback.Errors.Any(e => e.ErrorNumber == (int)CssErrorCode.NestingDepthExceeded), Is.True);

            // Clone preserves MaxNestingDepth
            var cloned = new CssSettings { MaxNestingDepth = 444 }.Clone();
            Assert.That(cloned.MaxNestingDepth, Is.EqualTo(444));
        }

        private void AssertMinified(string source, string expected)
        {
            var result = Uglify.Css(source);
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo(expected));
        }
    }
}
