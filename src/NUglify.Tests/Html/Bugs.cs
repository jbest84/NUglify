// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Text;
using System.Text.RegularExpressions;
using NUglify.Html;
using NUnit.Framework;

namespace NUglify.Tests.Html
{
    [TestFixture]
    public class Bugs : TestHtmlParserBase
    {
        [Test]
        public void Bug73()
        {
            var settings = new HtmlSettings();

            input = @"
<p>para1</p>
<!-- <div class=""block__element--modifier"">something</div> -->
<h2>heading2</h2>
";
            equal(minify(input, settings), "<p>para1<h2>heading2</h2>");
        }
		
        [Test]
        public void Bug119()
        {
            input = "This is a fragment </p> and it continues here <a>";
            var htmlToText = Uglify.HtmlToText(input);
            equal(htmlToText.Code, "This is a fragment and it continues here ");
        }

        [Test]
        public void Bug169()
        {
	        input = "<html><head><title>Please indent me properly</title></head></html>";
	        var htmlSettings = HtmlSettings.Pretty();
	        htmlSettings.Indent = "\t";
	        var htmlToText = Uglify.Html(input, htmlSettings);
	        equal(htmlToText.Code, @"<html>
	<head>
		<title>
			Please indent me properly
		</title>
	</head>
</html>");
        }

        [Test]
        public void Bug170()
        {
	        input = "<html><head><title>Please indent me properly</title></head></html>";
	        var htmlSettings = HtmlSettings.Pretty();
	        htmlSettings.Indent = "\t";
	        htmlSettings.OutputTextNodesOnNewLine = false;
	        var htmlToText = Uglify.Html(input, htmlSettings);
	        equal(htmlToText.Code, @"<html>
	<head>
		<title>Please indent me properly</title>
	</head>
</html>");
        }
		[Test]
        public void Bug171()
        {
	        input = @"
<div>
	<pre>format 
me
	properly
 </pre>
</div>";
	        var htmlSettings = HtmlSettings.Pretty();
	        htmlSettings.IsFragmentOnly = true;
	        var htmlToText = Uglify.Html(input, htmlSettings);
	        equal(htmlToText.Code, @"<div>
  <pre>format 
me
	properly
 </pre>
</div>");
        }

		[Test]
        public void Bug172()
        {
	        input = @"
<div>
	<p onclick=""doSomething(1 + 2); "">click me</p>
</div>";
			var htmlSettings = new HtmlSettings();
			var htmlToText = Uglify.Html(input, htmlSettings);
			equal(htmlToText.Code, @"<div><p onclick=doSomething(3)>click me</div>");
        }

		[Test]
        public void Bug174()
        {
	        input = @"
<html>
	<head>
		<script>let x = 1; 
let y = function() { foo() }</script>
		<script></script>
		<style>h1 { color: red; }</style>
	</head>
</html>";
	        var htmlSettings = HtmlSettings.Pretty();
	        htmlSettings.Indent = "\t";
	        var htmlToText = Uglify.Html(input, htmlSettings);
	        equal(htmlToText.Code, @"<html>
	<head>
		<script>
			let x = 1; 
			let y = function() { foo() }
		</script>
		<script>
		</script>
		<style>
			h1 { color: red; }
		</style>
	</head>
</html>");
		}

		[Test]
		public void Bug182()
		{
			input = @"
<div class=defaultHeader style=""text-align: center; background-color: #00bfff"">
test
</div>";
			var htmlSettings = HtmlSettings.Pretty();
			htmlSettings.Indent = "\t";
			htmlSettings.IsFragmentOnly = true;
			var htmlToText = Uglify.Html(input, htmlSettings);
			equal(htmlToText.Code, @"<div class=""defaultHeader"" style=""text-align: center; background-color: #00bfff;"">
	test
</div>");
		}

		[Test]
		public void Bug184()
		{
			input = @"<div>
	<a>(Show)</a>
	<a>(Hide)</a>
</div>
<div>
	Inline text
	<a>(Show)</a>
	Between As
	<a>(Hide)</a>
</div>";
			var htmlSettings = HtmlSettings.Pretty();
			htmlSettings.RemoveOptionalTags = false;
			htmlSettings.Indent = "\t";
			htmlSettings.IsFragmentOnly = true;
			htmlSettings.OutputTextNodesOnNewLine = false;

			var htmlToText = Uglify.Html(input, htmlSettings);
			equal(htmlToText.Code, @"<div>
	<a>(Show)</a> <a>(Hide)</a>
</div>
<div>
	Inline text <a>(Show)</a> Between As <a>(Hide)</a>
</div>");
		}

		[Test]
		public void Bug206_MOTW()
		{
			var settings = HtmlSettings.Pretty();
			settings.Indent = "\t";
			settings.OutputTextNodesOnNewLine = false;
			settings.RemoveComments = true;
			settings.KeepCommentsRegex.Add(new Regex(@"saved from url="));

			input = @"<!-- saved from url=(0014)about:internet -->
<!DOCTYPE html>
<html>
<body>
<p>test</p>
</body>
</html>";
			equal(minify(input, settings), "<!-- saved from url=(0014)about:internet -->\n<!DOCTYPE html>\n<html>\n	<body>\n		<p>test</p>\n	</body>\n</html>");
		}

		[Test]
		public void Bug192()
		{
			var settings = HtmlSettings.Pretty();
			settings.RemoveOptionalTags = false;
			settings.Indent = "\t";
			settings.IsFragmentOnly = true;
			settings.OutputTextNodesOnNewLine = false;

			input = @"<%@ Page Title=""Computadores"" Language=""C#"" MaintainScrollPositionOnPostback=""true"" %>
<div>
	<a>(Show)</a>
</div>
<%-- comment --%>
<div>
	text
</div>";
			equal(minify(input, settings), @"<%@ Page Title=""Computadores"" Language=""C#"" MaintainScrollPositionOnPostback=""true"" %>
<div>
	<a>(Show)</a>
</div>
<%-- comment --%>
<div>text</div>");
		}


		[Test]
		public void Bug211()
		{
			input = "<p>Hello</p><p>This is a test<br/>This is another test</p><p>&nbsp;</p><p>Something</p>";
			var htmlToText = Uglify.HtmlToText(input, HtmlToTextOptions.KeepStructure);
			equal(htmlToText.Code, "Hello\nThis is a test\nThis is another test\n \nSomething\n");
		}



		[Test]
		public void Bug311()
		{
			HtmlSettings settings = new HtmlSettings();
			settings.TagsCaseSensitive = true;
			input = "<TagName>Case sensitive</TagName>";
			var htmlToText = Uglify.Html(input, settings);
			equal(htmlToText.Code, input);
		}

		[Test]
		public void Bug435()
		{
			var settings = new HtmlSettings();
			input = "<a hx-boost=true></a>";
			var htmlToText = Uglify.Html(input, settings);
			equal(htmlToText.Code, "<a hx-boost=true></a>");
		}

		[Test]
		public void Bug352()
		{
			input = """<h1><font face="Arial">Hello this is a page.</font></h1><p><font face="Arial" size="4"><br></font></p><h1><font face="Arial" size="4">C&#237;m</font></h1><p><font face="Arial" size="4"><br></font></p><p><font face="Arial" size="4">Bekezd&#233;s</font></p>""";
			var htmlToText = Uglify.HtmlToText(input, HtmlToTextOptions.None, null);

			equal(htmlToText.Code, "Hello this is a page. Cím Bekezdés ");
			Assert.That(htmlToText.Errors, Is.Empty);

			input = "<h1>test</h1>";
			htmlToText = Uglify.HtmlToText(input, HtmlToTextOptions.None, null);

			equal(htmlToText.Code, "test ");
			Assert.That(htmlToText.Errors, Is.Empty);
		}

		[Test]
		public void Bug348()
		{
			var settings = HtmlSettings.Pretty();
			settings.IsFragmentOnly = true;

			input = "<pre><code>let x = 1\nlet y = 3\n</code></pre>";
			var html = Uglify.Html(input, settings);
			equal(html.Code, "<pre><code>let x = 1\nlet y = 3\n</code></pre>");
			Assert.That(html.Errors, Is.Empty);

			input = "<pre><code>let x = 1\nlet y = 3</code></pre>";
			html = Uglify.Html(input, settings);
			equal(html.Code, "<pre><code>let x = 1\nlet y = 3</code></pre>");
			Assert.That(html.Errors, Is.Empty);
		}

		[Test]
		public void Bug420_CustomPropertiesStartingWithDigitsArePreservedInPrettyHtml()
		{
			input = @"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <title>Document</title>
</head>
<body>
    <div style=""--9c00fd5c:red;"">
        <div style=""color: var(--9c00fd5c);"">font color</div>
    </div>
</body>
</html>";

			var settings = HtmlSettings.Pretty();
			settings.Indent = "\t";

			equal(minify(input, settings), @"<!DOCTYPE html>
<html lang=""en"">
	<head>
		<meta charset=""UTF-8"" />
		<title>
			Document
		</title>
	</head>
	<body>
		<div style=""--9c00fd5c: red;"">
			<div style=""color: var(--9c00fd5c);"">
				font color
			</div>
		</div>
	</body>
</html>");
		}

		[TestCase("Html")]
		[TestCase("HtmlFragment")]
		[TestCase("HtmlToText")]
		public void DeeplyNestedHtmlDoesNotStackOverflow(string mode)
		{
			const int depth = 25000;
			var sb = new StringBuilder(depth * 11 + 1);
			for (var i = 0; i < depth; i++) sb.Append("<div>");
			sb.Append('x');
			for (var i = 0; i < depth; i++) sb.Append("</div>");

			UglifyResult result;
			if (mode == "HtmlToText")
			{
				result = Uglify.HtmlToText(sb.ToString());
			}
			else if (mode == "HtmlFragment")
			{
				result = Uglify.Html(sb.ToString(), new HtmlSettings { IsFragmentOnly = true });
			}
			else
			{
				result = Uglify.Html(sb.ToString());
			}

			Assert.That(result.HasErrors, Is.True,
				() => "Expected nesting depth error for deeply nested HTML.");
		}

		[Test]
		public void ModerateHtmlNestingStillSucceeds()
		{
			const int depth = 50;
			var sb = new StringBuilder(depth * 11 + 1);
			for (var i = 0; i < depth; i++) sb.Append("<div>");
			sb.Append('x');
			for (var i = 0; i < depth; i++) sb.Append("</div>");

			var html = sb.ToString();
			var result = Uglify.Html(html);
			Assert.That(result.HasErrors, Is.False,
				() => "Unexpected HTML errors: " + string.Join("; ", result.Errors));
			equal(result.Code, html);

			var textResult = Uglify.HtmlToText(html);
			Assert.That(textResult.HasErrors, Is.False);
			equal(textResult.Code, "x ");
		}

		[Test]
		public void ConfigurableHtmlMaxNestingDepthIsRespected()
		{
			string BuildNested(int depth)
			{
				var sb = new StringBuilder(depth * 11 + 1);
				for (var i = 0; i < depth; i++) sb.Append("<div>");
				sb.Append('x');
				for (var i = 0; i < depth; i++) sb.Append("</div>");
				return sb.ToString();
			}

			var html50 = BuildNested(50);
			var restricted = Uglify.Html(html50, new HtmlSettings { MaxNestingDepth = 20 });
			Assert.That(restricted.HasErrors, Is.True);

			var html300 = BuildNested(300);
			Assert.That(Uglify.Html(html300).HasErrors, Is.True);
			var raised = Uglify.Html(html300, new HtmlSettings { MaxNestingDepth = 350 });
			Assert.That(raised.HasErrors, Is.False,
				() => "Unexpected HTML errors: " + string.Join("; ", raised.Errors));
			equal(raised.Code, html300);

			// Non-positive value falls back to default (256)
			var fallback = Uglify.Html(html300, new HtmlSettings { MaxNestingDepth = 0 });
			Assert.That(fallback.HasErrors, Is.True);
		}
    }
}
