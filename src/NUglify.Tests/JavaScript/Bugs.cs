using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using NUglify.Html;
using NUglify.JavaScript;
using NUglify.JavaScript.Syntax;
using NUglify.Tests.JavaScript.Common;
using NUnit.Framework;

namespace NUglify.Tests.JavaScript
{
    [TestFixture]
    public class Bugs
    {
      
		[Test]
        public void Bug35()
        {
            TestHelper.Instance.RunErrorTest();
        }

		[Test]
        public void Bug57()
        {
            TestHelper.Instance.RunErrorTest(JSError.SyntaxError);
        }
      
		[Test]
        public void Bug63()
        {
            TestHelper.Instance.RunErrorTest(JSError.NoLeftParenthesis, JSError.ExpressionExpected, JSError.NoLeftCurly, JSError.BadSwitch);
        }

		[Test]
        public void Bug70()
        {
            TestHelper.Instance.RunTest();
        }


		[Test]
        public void Bug76()
        {
            TestHelper.Instance.RunTest("-rename:all");
        }

		
		[Test, Ignore("This is broken in .NET framework, can't be fixed by the developer")]
        public void Bug78()
        {
            TestHelper.Instance.RunTest();
        }
		
        [Test]
        public void Bug79()
        {
            TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug80()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug87()
        {
            TestHelper.Instance.RunTest("-reorder:false -fnames:lock -unused:remove -rename:all");
        }

        [Test]
        public void Bug92()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug94()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug120()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug138()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug139()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug139_A()
        {
            // previously these would throw exceptions because the closing backtick was skipped, creating an invalid ast
            // manually define cr and lfs to be sure we dont have platform silliness


            var uglifyResult = Uglify.Js("var testString = `" + (char)10 + @"`;
            testString += `} async init(){ }`;");
            Assert.That(uglifyResult.Code, Is.EqualTo("var testString=`\n`+`} async init(){ }`"));

            // CR
            uglifyResult = Uglify.Js("var testString = `"+ (char)13 +@"`;

            testString += `} async init(){ }`;");
            Assert.That(uglifyResult.Code, Is.EqualTo("var testString=`\r`+`} async init(){ }`"));

            // LF
            uglifyResult = Uglify.Js("var testString = `" + (char)10 + @"`;
            testString += `} async init(){ }`;");
            Assert.That(uglifyResult.Code, Is.EqualTo("var testString=`\n`+`} async init(){ }`"));

            // CRLF
            uglifyResult = Uglify.Js("var testString = `" + (char)13 + (char)10 + @"`;
            testString += `} async init(){ }`;");
            Assert.That(uglifyResult.Code, Is.EqualTo("var testString=`\r\n`+`} async init(){ }`"));

            //LFCR
            uglifyResult = Uglify.Js("var testString = `" + (char)10 + (char)13 + @"`;
            testString += `} async init(){ }`;");
            Assert.That(uglifyResult.Code, Is.EqualTo("var testString=`\n\r`+`} async init(){ }`"));

        }

        [Test]
        public void Bug156()
        {
	        TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug158()
        {
            AssertMinified(@"
let TryParseLong = function (str, defaultValue) {
    var retValue = defaultValue;
    if (str !== null) {
        if (str.length > 0 && str.length <= 19) {
            if (!isNaN(str)) {
                if (BigInt(str) < BigInt(""9223372036854775807"")) {
                    retValue = BigInt(str);
                }
                console.log(retValue);
            }
        }
    }
};", "let TryParseLong=function(n,t){var i=t;n!==null&&n.length>0&&n.length<=19&&(isNaN(n)||(BigInt(n)<9223372036854775807n&&(i=BigInt(n)),console.log(i)))}");
        }

        [Test]
        public void Bug159()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }


        [Test]
        public void Bug160()
        {
	        TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug163()
        {
	        TestHelper.Instance.RunTest("-js:module");
        }

        [Test]
        public void Bug181()
        {
	        var uglifyResult = Uglify.Js("function foo() { return 1; }",
		        new CodeSettings {Indent = "   ", OutputMode = OutputMode.MultipleLines});
	        Assert.That(uglifyResult.Code, Is.EqualTo("function foo()\n{\n   return 1\n}"));
        }

        [Test]
        public void Bug197()
        {
	        TestHelper.Instance.RunTest("-pretty -line:m,\t");
        }

        [Test]
        public void Bug199JSON()
        {
	        TestHelper.Instance.RunTest("-js:json");
        }

        [Test]
        public void Bug199JS()
        {
	        TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug342()
        {
            AssertMinified(
                "import bar, { foo } from './module.js'",
                "import bar,{foo}from\"./module.js\"");
        }

        [Test]
        public void Bug339()
        {
            AssertMinifiedReparses(@"
function test(a) {
    const { IsTransitionDataset } = a;
    if (IsTransitionDataset) {
        return;
    }
    const left = 3;
    const e = $(""a"").css('left', left + ""px"");
}
test('');
");
            AssertMinifiedReparses(@"
function test(a) {
    const { IsTransitionDataset } = a;
    if (IsTransitionDataset) {
        return;
    }
    let left = 3;
    let e = $(""a"").css('left', left + ""px"");
}
test('');
");
            AssertMinifiedReparses(@"
define(""MyModule"", [], () => {
    return {
        myProperty: () => {
            if (someCondition()) {
                const var1 = func1();
                const var2 = func2();
            }
        }
    };
});
");
            var result = Uglify.Js(@"
if (someCondition()) {
    class Test {}
}
");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("if(someCondition()){class n{}}"));
            AssertMinifiedReparses(@"
if (someCondition()) {
    class Test {}
}
");
        }


        [Test]
        public void Bug199_SourceMap()
        {
	        UglifyResult result;

	        string sFileContent = @"define(""moment"", [], function() { return (function(modules) { })
({
	/***/ ""./node_modules/moment/locale sync recursive ^\\.\\/.*$"":
	/*! no static exports found */
	/***/ (function(module, exports, __webpack_require__) { } ) } ) } )";

	        var builder = new StringBuilder();
	        using (TextWriter mapWriter = new StringWriter(builder))
	        {
		        using (var sourceMap = new V3SourceMap(mapWriter))
		        {
			        sourceMap.MakePathsRelative = false;

			        var settings = new CodeSettings();
                    settings.LineTerminator = "\n";
			        settings.SymbolsMap = sourceMap;
			        sourceMap.StartPackage(@"C:\some\long\path\to\js", @"C:\some\other\path\to\map");

			        result = Uglify.Js(sFileContent, @"C:\some\path\to\output\js", settings);
		        }
	        }

	        var expected = "define(\"moment\",[],function(){return function(){}({\"./node_modules/moment/locale sync recursive ^\\\\.\\\\/.*$\":function(){}})})\n//# sourceMappingURL=C:\\some\\other\\path\\to\\map\n";
	        Assert.That(result.Code.Replace("\r\n", "\n"), Is.EqualTo(expected));

	        var actual = builder.ToString().Replace("\r\n", "\n");
	        var expectedMap = @"{
""version"":3,
""file"":""C:\\some\\long\\path\\to\\js"",
""mappings"":""AAAAA,MAAM,CAAC,QAAQ,CAAE,CAAA,CAAE,CAAE,QAAQ,CAAA,CAAG,CAAE,OAAQ,QAAQ,CAAA,CAAU,EAC5D,CAAC,CACM,wDAAwD,CAEvDC,QAAQ,CAAA,CAAuC,EAHtD,CAAD,CADgC,CAA1B"",
""sources"":[""C:\\some\\path\\to\\output\\js""],
""names"":[""define"",""./node_modules/moment/locale sync recursive ^\\.\\/.*$""]
}
".Replace("\r\n", "\n");
	        Assert.That(actual, Is.EqualTo(expectedMap));
        }

        [Test]
        public void Bug200()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }


        [Test]
        public void Bug201()
        {
	        TestHelper.Instance.RunErrorTest("-rename:all");
        }

        [Test]
        public void Bug204()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }
		
        [Test]
        public void Bug205()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }
        
        [Test]
        public void Bug214()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug215()
        {
	        TestHelper.Instance.RunErrorTest("-rename:all");
        }

        [Test]
        public void Bug216()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug241()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug253()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void Bug261()
        {
            // block-scoped object destructuring should preserve the property name and
            // only rename the bound variable when a default value is present
            AssertMinified(@"
{
    const opts = { environment: 'dev' };
    const { environment = 'prod' } = opts;
}", "{const{environment:n=\"prod\"}={environment:\"dev\"}}");

            // top-level destructuring already behaves, and this locks in that baseline
            AssertMinified(@"
const opts = { environment: 'dev' };
const { environment = 'prod' } = opts;
", "const opts={environment:\"dev\"},{environment=\"prod\"}=opts");

            // top-level const bindings are not auto-renamed, so later references should still
            // use the original binding name while keeping shorthand output intact
            AssertMinified(@"
const opts = { environment: 'dev' };
const { environment = 'prod' } = opts;
console.log(environment);
", "const opts={environment:\"dev\"},{environment=\"prod\"}=opts;console.log(environment)");

            // block-scoped bindings can be renamed, and later references must stay in sync with
            // the renamed local while preserving the original property name
            AssertMinified(@"
{
    const opts = { environment: 'dev' };
    const { environment = 'prod' } = opts;
    console.log(environment);
}", "{const{environment:n=\"prod\"}={environment:\"dev\"};console.log(n)}");

            // constructor parameter destructuring should keep property names intact and
            // only rename the local bindings introduced by the pattern
            AssertMinified(@"
class TestClass {
    constructor({
        property1,
        property2 = 'value2',
        property3 = 1,
        property4 = false
    }) {
        const test1 = property1 || 123;
        const test2 = `foo_${property2}`;
        const test3 = property3 * 10;
        const test4 = property4 ? 1 : 2;
    }
}", "class TestClass{constructor({property1:n,property2:t=\"value2\",property3:i=1,property4:r=false}){const u=n||123,f=`foo_${t}`,e=i*10,o=r?1:2}}");
        }

        [Test]
        public void Bug264()
        {
	        TestHelper.Instance.RunErrorTest("-rename:all");
        }

        [Test]
        public void Bug266()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug274()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug279()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug284()
        {
	        TestHelper.Instance.RunErrorTest("-rename:all", JSError.NoSemicolon, JSError.ExpressionExpected, JSError.SyntaxError, JSError.UndeclaredFunction, JSError.UndeclaredVariable);
        }

        [Test]
        public void Bug285()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug290()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug293()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug298()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug300()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug301()
        {
	        TestHelper.Instance.RunErrorTest("-rename:all", JSError.SyntaxError,
                JSError.StatementBlockExpected, JSError.UndeclaredVariable, JSError.UndeclaredFunction);
        }

        [Test]
        public void Bug305()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug312()
        {
            var source = @"
  <!--
  var test = true;
  var test1 = false;
  var test 3 = ""maybe"";
  -->
";

            Assert.DoesNotThrow(() =>
            {
                var result = Uglify.Js(source);
                Assert.That(result.HasErrors, Is.True);
            });
        }

        [Test]
        public void Bug325()
        {
            var jsCode = @"
var MyTest = /** @class */ (function () {
    function MyTest() {
    }
    Object.defineProperty(MyTest.prototype, ""AnyDetail"", {
        get: function () {
            var _a, _b;
            return (_b = ((_a = this.myArray) === null || _a === void 0 ? void 0 : _a.length) > 0) !== null && _b !== void 0 ? _b : false;
        },
        enumerable: false,
        configurable: true
    });
    MyTest.prototype.RefreshData = function (data) {
        this.myArray = data;
    };
    return MyTest;
}());
//# sourceMappingURL=test.g.jso.map
";

            var settings = new CodeSettings
            {
                PreserveFunctionNames = true,
                TermSemicolons = true,
                LocalRenaming = LocalRenaming.KeepAll
            };

            var result = Uglify.Js(jsCode, settings);

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Does.Not.Contain("return!0&&_b!==void 0?_b:!1"),
                "The broken rewrite from bug #325 drops the assignment into _b and changes the getter result.");
            Assert.That(result.Code, Does.Contain("return((_b=((_a=this.myArray)===null||_a===void 0?void 0:_a.length)>0),!0)&&_b!==void 0?_b:!1"),
                "The minified getter should preserve the assignment into _b before the nullish-coalescing fallback.");
        }

        [Test]
        public void Bug306()
        {
	        TestHelper.Instance.RunTest("-js:json");
        }

        [Test]
        public void Bug345()
        {
            TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug349()
        {
            var parser = new JSParser();
            var block = parser.Parse("var [name = \"\", email = \"\"] = fields;");
            var declaration = block[0] as VarDeclaration;
            var binding = declaration?[0].Binding as ArrayLiteral;
            var referencePattern = BindingTransform.FromBinding(binding) as ArrayLiteral;

            Assert.That(referencePattern, Is.Not.Null);
            Assert.That(referencePattern.Elements.Count, Is.EqualTo(2));

            var first = referencePattern.Elements[0] as InitializerNode;
            Assert.That(first, Is.Not.Null);
            Assert.That(first.Binding, Is.TypeOf<LookupExpression>());
            Assert.That(((LookupExpression)first.Binding).Name, Is.EqualTo("name"));
            Assert.That(first.Initializer, Is.TypeOf<ConstantWrapper>());

            var second = referencePattern.Elements[1] as InitializerNode;
            Assert.That(second, Is.Not.Null);
            Assert.That(second.Binding, Is.TypeOf<LookupExpression>());
            Assert.That(((LookupExpression)second.Binding).Name, Is.EqualTo("email"));
            Assert.That(second.Initializer, Is.TypeOf<ConstantWrapper>());
        }

        [Test]
        public void Bug353()
        {
            TestHelper.Instance.RunErrorTest();
        }

        [Test]
        public void Bug360()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug365()
        {
	        TestHelper.Instance.RunTest("-rename:all -const:moz");
        }

        [Test]
        public void Bug375()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug389()
        {
            AssertMinified(@"
function init() {
    if (window.a == null) return;
    let sel = 1;
    function desel() {
        sel = -1;
    }
    desel();
}", "function init(){if(window.a==null)return;let n=1;function t(){n=-1}t()}");
        }

        [Test]
        public void Bug391()
        {
	        TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug394()
        {
            TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug399()
        {
            var result = Uglify.Js(@"
function fun(item){
    if (createmode == true) {
        let a = 'a';
        var b = 'b';
        if(a && b != null ) {
            let Maker = 'c';
            let obj = {a:a,Closed:1,Closer:Maker,CloseDate:new Date()};
            let rejust= null;
        }
    }
}

var createmode = true;
fun(null);");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("function fun(){if(createmode==!0){let t=\"a\";var n=\"b\";if(t&&n!=null){let n={a:t,Closed:1,Closer:\"c\",CloseDate:new Date}}}}var createmode=!0;fun(null)"));
        }

        [Test]
        public void Bug403()
        {
            TestHelper.Instance.RunErrorTest();
        }

        [Test]
        public void Bug402()
        {
            var result = Uglify.Js(@"
const findByCriteriaRecursive = function (collection, criteria) {
    var _a, _b;
    var myNextCollection = [];
    for (var _i = 0, collection_1 = collection; _i < collection_1.length; _i++) {
        var myOption = collection_1[_i];
        if (myOption.criteria === criteria) {
            return myOption;
        }
        if ((_b = ((_a = myOption.subItems) === null || _a === void 0 ? void 0 : _a.length) > 0) !== null && _b !== void 0 ? _b : false) {
            myNextCollection.push.apply(myNextCollection, myOption.subItems);
        }
    }
    if (myNextCollection.length > 0) {
        return findByCriteriaRecursive(myNextCollection, criteria);
    }
    return null;
};");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("const findByCriteriaRecursive=function(n,t){for(var i,u,f,r=[],e=0,o=n;e<o.length;e++){if(i=o[e],i.criteria===t)return i;(((f=((u=i.subItems)===null||u===void 0?void 0:u.length)>0),!0)&&f!==void 0?f:!1)&&r.push.apply(r,i.subItems)}return r.length>0?findByCriteriaRecursive(r,t):null}"));
        }

        [Test]
        public void Bug405()
        {
            var result = Uglify.Js(@"
(function(){
    var v1 = true;
    function someFunction() {
        if (true) {
            myFunction();
            function myFunction() {
            }
        }
        function otherFunction() {
            console.log({v1});
        }
        otherFunction();
    }
    someFunction();
})();");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Does.Contain("console.log({v1:n})"));
            Assert.That(result.Code, Does.Contain("if(1){i();function i(){}}"));
            Assert.That(result.Code, Does.Not.Contain("if(1){n();function n(){}}"));
        }

        [Test]
        public void Bug324()
        {
            var result = Uglify.Js(@"
$(document).ready(function () {
    let test = 123;
    if (!window.a) {
        function idle() {
            console.log(""test"")
        }
        if (window.b) {
            b(idle)
        } else {
            setTimeout(idle, 500)
        }
    }
    function cancelTest() {
        console.log(""test2"")
    }
    function why() {
        console.log(""test3"")
    }
    window.test(why, cancelTest)
});");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("$(document).ready(function(){function n(){console.log(\"test2\")}function t(){console.log(\"test3\")}if(!window.a){function i(){console.log(\"test\")}window.b?b(i):setTimeout(i,500)}window.test(t,n)})"));
        }

        [Test]
        public void Bug406()
        {
            var settings = new CodeSettings
            {
                OutputMode = OutputMode.MultipleLines,
                LocalRenaming = LocalRenaming.CrunchAll,
                PreserveFunctionNames = false,
                PreserveImportantComments = false,
                QuoteObjectLiteralProperties = false,
                RemoveFunctionExpressionNames = true,
                RemoveUnneededCode = true,
                RenamePairs = @"MyClass=a,field=b,method=c,property=d,myVar=e",
                ReorderScopeDeclarations = true,
                StrictMode = false,
                StripDebugStatements = true,
                TermSemicolons = false,
                WarningLevel = int.MaxValue
            };

            var result = Uglify.Js(@"
class MyClass
{
    constructor(field)
    {
        this.field = field;
    }

    method()
    {
        field++;
    }

    get property()
    {
        return field;
    }
}

var myVar = new MyClass();
myVar.method();
var property = myVar.property;", settings);

            Assert.That(result.Code, Does.Contain("class a"));
            Assert.That(result.Code, Does.Contain("constructor(b)"));
            Assert.That(result.Code, Does.Contain("c()"));
            Assert.That(result.Code, Does.Contain("get d()"));
            Assert.That(result.Code, Does.Contain("e.c()"));
            Assert.That(result.Code, Does.Contain("e.d"));
            Assert.That(result.Code, Does.Not.Contain("method()"));
            Assert.That(result.Code, Does.Not.Contain("get property()"));
            Assert.That(result.Code, Does.Not.Contain(".method()"));
            Assert.That(result.Code, Does.Not.Contain(".property"));
        }
      
        public void Bug429()
        {
            TestHelper.Instance.RunTest("-rename:all");
        }

        [Test]
        public void Bug437()
        {
            AssertNoStrictModeErrors("const { options, labels, options: { labels: labelOptions } } = this;");
            AssertNoStrictModeErrors("({ options, labels, options: { labels: labelOptions } } = this);");
            AssertNoStrictModeErrors("function test({ options, labels, options: { labels: labelOptions } }) { return labelOptions; }");
            AssertNoStrictModeErrors("var test = ({ options, labels, options: { labels: labelOptions } }) => labelOptions;");
        }

        [Test]
        public void Bug357()
        {
            var result = Uglify.Js(@"
document.addEventListener(""DOMContentLoaded"", () => {
    const body = document.querySelector(""body"");
    if (!body) {
        return;
    }
    const foo = ""bar"";
    doIt();
    function doIt() {
        console.log(foo);
    }
});");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("document.addEventListener(\"DOMContentLoaded\",()=>{const n=document.querySelector(\"body\");if(!n)return;const t=\"bar\";function i(){console.log(t)}i()})"));
        }

        [Test]
        public void Bug440()
        {
            AssertMinified(@"
var func1 = function () {
var var1 = someFunc();

var func2 = function () {
    try {
        someFunc2(var1);

        var comments = someFunc4('comments');
        var poItems = someFunc4('poItems');
        var showRejection = someFunc4('showRejection');
        var btnAddComment = someFunc4('btnAddComment ')
        var btnComment = someFunc4('btnShowComments')
        var btnMatchPOLine = someFunc4('matchPO')
        
        let comments2 = someFunc4(""comments2"");
        let vendor = someFunc4(""vendor"");
        let invoiceData = someFunc4(""invoiceData"");
        let invoiceItems = someFunc4(""invoiceItems"");
        let poItem2 = someFunc4(""poItem2"");
        let rejectionReason = someFunc4(""rejectionReason"");
        let rejectionReason2 = someFunc4(""rejectionReason2"");
    }
    catch (err) {
        someFunc3(err)
    }
};
}", "var func1=function(){var n=someFunc(),t=function(){try{someFunc2(n);var i=someFunc4(\"comments\"),r=someFunc4(\"poItems\"),u=someFunc4(\"showRejection\"),f=someFunc4(\"btnAddComment \"),e=someFunc4(\"btnShowComments\"),o=someFunc4(\"matchPO\");let t=someFunc4(\"comments2\"),s=someFunc4(\"vendor\"),h=someFunc4(\"invoiceData\"),c=someFunc4(\"invoiceItems\"),l=someFunc4(\"poItem2\"),a=someFunc4(\"rejectionReason\"),v=someFunc4(\"rejectionReason2\")}catch(t){someFunc3(t)}}}");
        }

        [Test]
        public void Bug442()
        {
            // a reference inside a destructuring default-value expression must be tracked as a
            // usage of the outer binding it refers to, so the binding isn't dropped/renamed
            // without updating the reference (which would produce a ReferenceError).

            // function parameter as the outer binding
            var result = Uglify.Js("function make(dep) { class C { constructor({ value = dep } = {}) { this.value = value; } } return C; }");
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Code, Is.EqualTo("function make(n){class t{constructor({value:t=n}={}){this.value=t}}return t}"));

            // const declaration as the outer binding
            result = Uglify.Js("function make(dep) { const { value = dep } = {}; return value; }");
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Code, Is.EqualTo("function make(n){const{value:t=n}={};return t}"));

            // arrow parameter as the outer binding
            result = Uglify.Js("var make = (dep) => { return ({ value = dep } = {}) => value; };");
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Code, Is.EqualTo("var make=n=>({value:t=n}={})=>t"));

            // array destructuring default referencing outer binding
            result = Uglify.Js("function make(dep) { function inner([ value = dep ] = []) { return value; } return inner; }");
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Code, Is.EqualTo("function make(n){function t([t=n]=[]){return t}return t}"));

            // array destructuring default in a const declaration
            result = Uglify.Js("function make(dep) { const [ value = dep ] = []; return value; }");
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Code, Is.EqualTo("function make(n){const[t=n]=[];return t}"));
        }

        [Test]
        public void Bug431()
        {
            var result = Uglify.Js(@"
var actions = {
    GOSUB: {
        action: function () {
            if (vidData.inputGrids.length != 0 && options[BC_const.CUSTOM_PROP.ValidaDati] == BC_const.VALIDA_DATI.Oggetto) {
                var actionState = {};
                let currentGrid;
                $(vidData.inputGrids).each(function () {
                    var gridName = this, grid = $('#'+gridName+'_grid', $videata);
                    let pageGrid = $videata.find('#' + gridName);
                    grid[0].ej2_instances[0].isEdit && (currentGrid = grid);
                });
                currentGrid ? (
                    actionState = function () {
                        let deferred = new $.Deferred;
                        return options.actionId
                            ? (
                                currentGrid.Wrapper().addDOMMethod(BC_const.EVENTS.GridRowSaved, function (success) {
                                    success ? deferred.resolve() : deferred.reject();
                                }),
                                currentGrid.Wrapper().callDOMMethod(BC_const.EVENTS.GridOutRiga)
                            )
                            : deferred.resolve(),
                            deferred.promise();
                    },
                    actionState().then(function () {
                        options.AMBITO && options.AMBITO.TIPO === BC_const.RIBBONBAR_BUTTON_AMBITO_TIPO.GrigliaNuovaRiga
                            && currentGrid.Wrapper().callDOMMethod(BC_const.EVENTS.GridNewRowPage);
                        $(container).Sistemi().goSub(options);
                    })
                ) : $(container).Sistemi().goSub(options);
            } else {
                $(container).Sistemi().goSub(options);
            }
        }
    }
};");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Does.Contain("var n={};let t;"));
            Assert.That(result.Code, Does.Not.Contain("var t,n;"));
        }

        [Test]
        public void Bug421()
        {
            var result = Uglify.Js("class Test{'allow-cache'(){}}");
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("class Test{\"allow-cache\"(){}}"));

            result = Uglify.Js("let o={'allow-cache'(){}}");
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("let o={\"allow-cache\"(){}}"));
        }

        [Test]
        public void Bug329()
        {
            var result = Uglify.Js("class Foo{delete(){}do(){}for(){}while(){}class(){}new(){}}");
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("class Foo{delete(){}do(){}for(){}while(){}class(){}new(){}}"));
        }

        [Test]
        public void Bug337()
        {
            AssertMinified(
                "let ga1 = (t) => ({1: 'a', 2: 'b', 3: 'c', 4: 'd', 5: 'e'})[t] ?? \"\";",
                "let ga1=n=>({1:\"a\",2:\"b\",3:\"c\",4:\"d\",5:\"e\"})[n]??\"\"");

            AssertMinified(
                @"let ga2 = (t) => {
    return ({
        1: 'a',
        2: 'b',
        3: 'c',
        4: 'd',
        5: 'e'
    })[t] ?? '';
};",
                "let ga2=n=>({1:\"a\",2:\"b\",3:\"c\",4:\"d\",5:\"e\"})[n]??\"\"");
        }

        [Test]
        public void Bug340()
        {
            AssertMinified(
                @"const VALIDATORS = {
    '*'() {
        return [];
    },
};",
                "const VALIDATORS={\"*\"(){return[]}}");

            AssertMinified(
                "const foo={'bar'(){}};",
                "const foo={\"bar\"(){}}");
        }

        [Test]
        public void Bug434()
        {
            var result = Uglify.Js("class TestElement extends HTMLElement { static [Symbol.hasInstance](instance) { return true; } }");
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("class TestElement extends HTMLElement{static[Symbol.hasInstance](){return!0}}"));
        }

        [Test]
        public void Bug425()
        {
            var result = Uglify.Js("$m=(e,t,n,o,r,s)=>{const{uid:a=t,...i}=n;}");
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("$m=(n,t,i)=>{const{uid:r=t,...u}=i}"));
        }

        [Test]
        public void Bug390()
        {
            var result = Uglify.Js(@"
const func = () => {
    const user = {
        avatar: Date(),
        timeline: Date(),
        backup: Date(),
        id: 123,
        name: 'Roman',
    };
    const { avatar, timeline, backup, ...copy } = user;
    return copy;
};
console.log(func());
");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("const func=()=>{const n={avatar:Date(),timeline:Date(),backup:Date(),id:123,name:\"Roman\"},{avatar:i,timeline:r,backup:u,...t}=n;return t};console.log(func())"));
        }

        [Test]
        public void Bug382()
        {
            var result = Uglify.Js(@"
function abc(def){
    alert(def);
}

export default { abc };
", new CodeSettings
            {
                RemoveUnneededCode = true
            });

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("function n(n){alert(n)}export default{abc:n}"));
        }

        [Test]
        public void Bug346()
        {
            var result = Uglify.Js(@"
validations
    .filter((validation) => !!validation)
    .forEach((validation) => {
        ({ validationValid, allInGroupEmpty, validForm } = this.ValidateValidation(validationValid, validation, allInGroupEmpty, validatorMessages, saveFrameId, validForm));
    });
", new CodeSettings
            {
                AmdSupport = true,
                EvalTreatment = EvalTreatment.MakeAllSafe,
                OutputMode = OutputMode.SingleLine,
                ScriptVersion = ScriptVersion.EcmaScript6,
                TermSemicolons = true,
                MinifyCode = true,
            });

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("validations.filter(n=>!!n).forEach(n=>{({validationValid,allInGroupEmpty,validForm}=this.ValidateValidation(validationValid,n,allInGroupEmpty,validatorMessages,saveFrameId,validForm));});"));
        }

        [Test]
        public void Bug130()
        {
            var result = Uglify.Js(@"
var test = function (async, a, b) {
    async = 1;
    async[1] = 2;
    async();
    async(a, b);
};
");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("var test=function(n,t,i){n=1;n[1]=2;n();n(t,i)}"));

            result = Uglify.Js(@"
function foo(out, async) {
  return async
    ? out.replace('x', 'y')
    : out.replace('w', 'y');
}
");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("function foo(n,t){return t?n.replace(\"x\",\"y\"):n.replace(\"w\",\"y\")}"));
        }

        [Test]
        public void ObjectDestructuringAssignmentToThisPropertyKeepsCallInsideParens()
        {
            AssertMinified(@"
class TEST {
    constructor() { }

    abc() {
        const _varA = 0;

        return { _varA };
    }

    def() {
        ({ varA: this._varA } = abc());
    }
}
", "class TEST{constructor(){}abc(){return{_varA:0}}def(){({varA:this._varA}=abc())}}");
        }

        [Test]
        public void Bug463()
        {
            var settings = new CodeSettings
            {
                TermSemicolons = true
            };

            void AssertTerminated(string source, string expected)
            {
                var result = Uglify.Js(source, settings);

                Assert.That(result.HasErrors, Is.False,
                    () => "Uglify errors:\n" + string.Join("\n", result.Errors));
                Assert.That(result.Code, Is.EqualTo(expected));
            }

            AssertTerminated(@"
const numbers = [1,2,3];
for (let i = 0; i < numbers.length; i++) {
    console.log(numbers[i]);
}
", "const numbers=[1,2,3];for(let n=0;n<numbers.length;n++)console.log(numbers[n]);");

            AssertTerminated(@"
const numbers = [1,2,3];
if (numbers[0]) {
    for (let i = 0; i < numbers.length; i++) {
        console.log(numbers[i]);
    }
} else {
    console.log(""else branch"");
}
", "const numbers=[1,2,3];if(numbers[0])for(let n=0;n<numbers.length;n++)console.log(numbers[n]);else console.log(\"else branch\");");

            AssertTerminated(@"
const numbers = [1,2,3];
for (const index in numbers) {
    console.log(numbers[index]);
}
", "const numbers=[1,2,3];for(const n in numbers)console.log(numbers[n]);");

            AssertTerminated(@"
const numbers = [1,2,3];
for (const number of numbers) {
    console.log(number);
}
", "const numbers=[1,2,3];for(const n of numbers)console.log(n);");

            AssertTerminated(@"
const numbers = [1,2,3];
let i = 0;
while (i < numbers.length) {
    console.log(numbers[i++]);
}
", "const numbers=[1,2,3];let i=0;while(i<numbers.length)console.log(numbers[i++]);");

            AssertTerminated(@"
var data = { number: 1 };
with (data) {
    console.log(number);
}
", "var data={number:1};with(data)console.log(number);");
        }

        [Test]
        public void Bug465()
        {
            var result = Uglify.Js(@"
var __awaiter = (this && this.__awaiter) || function (generator) {};

$(() => __awaiter(function* () {}));

var hd;

const selector = '#hw';

function f() {
  return __awaiter(function* (c = false) {
      try {
      } catch (error) {
          $(selector).slideToggle(() => {
          });
      }
  });
}
");

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
        }

        [Test]
        public void Bug466()
        {
            AssertDoesNotThrow(@"
var var1;
(function (O) {})(O);
var var2;
const key = ""key"";
function functionA() {  }
function functionB() { O.myFunction(key); }
");

            AssertDoesNotThrow(@"
for (var k in obj) {}
var var2;
const key = ""key"";
function functionB() { O.myFunction(key); }
");
        }

        [Test]
        public void Bug468()
        {
            AssertMinified("var x = a ?? (b || c);", "var x=a??(b||c)");
            AssertMinified("var x = a ?? (b && c);", "var x=a??(b&&c)");
        }

        [Test]
        public void Bug471()
        {
            AssertMinified("let x = this._append`M${y}`;", "let x=this._append`M${y}`");
            AssertMinified("this._append`M${this._x0 = this._x1 = +x},${this._y0 = this._y1 = +y}`;",
                "this._append`M${this._x0=this._x1=+x},${this._y0=this._y1=+y}`");
            AssertMinified("this._append`Z`;", "this._append`Z`");
            AssertMinified("obj.append`M${y}`;", "obj.append`M${y}`");
            AssertMinified("this.path.append`M${y}`;", "this.path.append`M${y}`");
            AssertMinified("String.raw`M${y}`;", "String.raw`M${y}`");
            AssertMinified(@"String.raw`\n${y}\u0041`;", @"String.raw`\n${y}\u0041`");
            AssertMinified(@"String.raw`\n`;", @"String.raw`\n`");
            AssertMinified(@"this._append`\n${y}\u0041`;", @"this._append`\n${y}\u0041`");
            AssertMinified(@"this._append `\n${y}\u0041`;", @"this._append`\n${y}\u0041`");
            AssertMinified("let x = this._append `M${y}` + suffix;", "let x=this._append`M${y}`+suffix");
            AssertMinified("let x = this._append`M${y}` + suffix;", "let x=this._append`M${y}`+suffix");
            AssertMinified("let x = this._append`M${y}`.length;", "let x=this._append`M${y}`.length");
            AssertMinified("this._append`M${y}`();", "this._append`M${y}`()");
            AssertMinified("this._append`M${y}``N${z}`;", "this._append`M${y}``N${z}`");
            AssertMinified("consume(this._append`M${y}`, z);", "consume(this._append`M${y}`,z)");
            AssertMinified("function draw(longName) { return this._append`M${longName}`; }",
                "function draw(n){return this._append`M${n}`}");
        }

        [Test]
        public void Bug473()
        {
            AssertMinified("let x = foo?.[\"bar\"];", "let x=foo?.bar");
            AssertMinified("let x = foo?.[\"b\" + \"ar\"];", "let x=foo?.bar");

            foreach (var source in new[]
            {
                "let x = foo?.[\"bar\"];",
                "let x = foo?.[\"b\" + \"ar\"];"
            })
            {
                var result = Uglify.Js(source, new CodeSettings { RenamePairs = "bar=baz" });
                Assert.That(result.Code, Is.EqualTo("let x=foo?.baz"));
            }
        }

        [Test]
        public void Bug477()
        {
            AssertMinified("var f = (a, b,) => a + b;", "var f=(n,t)=>n+t");
            AssertMinified("var g = (a = 1, b = 2,) => a + b;", "var g=(n=1,t=2)=>n+t");
            AssertMinified("var f = (a,) => a;", "var f=n=>n");
            AssertMinified("var f = (a, b, c,) => a + b + c;", "var f=(n,t,i)=>n+t+i");
            AssertMinified("var f = async (a = 1, b = 2,) => a + b;", "var f=async(n=1,t=2)=>n+t");
            AssertMinified("var f = ({a}, [b],) => a + b;", "var f=({a:n},[t])=>n+t");
            AssertMinified("var f = (a, b, /* trailing */) /* arrow */ => { return a + b; };", "var f=(n,t)=>n+t");
            AssertMinified("var f = (a = (1, 2), b = (c,) => c,) => a + b(3);", "var f=(n=(1,2),t=n=>n)=>n+t(3)");
            AssertMinified("function h(a, b,) { return a + b; }", "function h(n,t){return n+t}");
            AssertMinified("var i = function (a, b,) {};", "var i=function(){}");
        }

        [Test]
        public void Bug477InvalidTrailingComma()
        {
            foreach (var source in new[]
            {
                "var f = (a, b,);",
                "var f = (a = (1,),) => a;",
                "var f = (...a,) => a;",
                "var f = (a, ...b,) => b;",
                "var f = (a, b, ...c,) => c;"
            })
            {
                var result = Uglify.Js(source);
                Assert.That(result.HasErrors, Is.True, source);
            }
        }

        [Test]
        public void Bug479()
        {
            const string source = "var NS;(function(NS){class A{h=NS.d(({ target })=>{this.f=$(target).val()},100)}NS.A=A})(NS||(NS={}));";
            var result = Uglify.Js(source, new CodeSettings { ScriptVersion = ScriptVersion.None });
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo("var NS;(function(n){class t{h=n.d(({target:n})=>{this.f=$(n).val()},100);}n.A=t})(NS||(NS={}))"));

            AssertMinified("class A { h = ({ target }) => target; }",
                "class A{h=({target:n})=>n;}");
            AssertMinified("class A { static h = ({ target }) => target; }",
                "class A{static h=({target:n})=>n;}");
            AssertMinified("class A { [(({ target }) => target)(event)] = 0; }",
                "class A{[(({target:n})=>n)(event)]=0;}");
            AssertMinified("class A { h = ({ outer: { target } }) => ({ target }); }",
                "class A{h=({outer:{target:n}})=>({target:n});}");
        }

        [Test]
        public void Bug479ClassFieldOptimization()
        {
            AssertMinified("class A { h = 1 + 2; }", "class A{h=3;}");
            AssertMinified("class A { h = (1 + 2); }", "class A{h=3;}");
            AssertMinified("class A { h = true ? 1 : 2; }", "class A{h=1;}");
            AssertMinified("class A { static h = 1 + 2; }", "class A{static h=3;}");
            AssertMinified("class A { ['a' + 'b'] = 1 + 2; }", "class A{[\"ab\"]=3;}");
        }

        [Test]
        public void ScopeReorderingHandlesStaleInsertionPointCandidates()
        {
            foreach (var source in new[]
            {
@"
/*! keep */
""use strict"";
var first;
const key = ""key"";
function functionA() { return key; }
var second;
",
@"
var first;
const key = ""key"";
class ClassA { method() { return key; } }
function functionA() { return key; }
var second;
",
@"
var first;
for (var i = 0; i < items.length; i++) {}
var second;
const key = ""key"";
function functionA() { return key; }
",
@"
var first;
for (var key in obj) {}
var second;
const value = ""value"";
function functionA() { return value; }
",
@"
var first;
while (condition) { var insideWhile = value; }
var second;
const key = ""key"";
function functionA() { return key; }
",
@"
var first;
with (obj) { var insideWith = value; }
var second;
const key = ""key"";
function functionA() { return key; }
",
@"
export function exported() { return key; }
var first;
const key = ""key"";
function functionA() { return key; }
var second;
",
            })
            {
                AssertDoesNotThrow(source);
            }
        }

        [Test]
        public void Bug482ObjectRestInNestedVar()
        {
            AssertMinified("function f(o) { var s = g(); if (o) { var { a, ...rest } = o; } return s; }",
                "function f(n){var t=g(),i,r;return n&&(({a:i,...r}=n)),t}");
            AssertMinifiedReparses("function f(o) { var s = g(); if (o) { var { a, ...rest } = o; } return s; }");
            AssertMinifiedReparses("function f(o) { var s = g(); try { var { a: { b }, ...rest } = o; } catch (e) {} return s; }");
            AssertMinifiedReparses("function f(o) { var s = g(); if (o) { var [a, , ...rest] = o; } return s; }");
        }

        [Test]
        public void Bug482UnreachableDestructuring()
        {
            var result = Uglify.Js("function f(n) { return n; let { v: i } = { v: 0 }; for (; i < 2; i++) { const { v: a } = { v: i }; } } console.log(f(1));");
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Code, Does.Not.Match(@"(?:let|var)\{[^}]+\}(?=[;}])"));
            AssertMinifiedReparses(result.Code);
        }

        [TestCase("var", "{ v: i }", "{ v: 0 }")]
        [TestCase("let", "{ v: i }", "{ v: 0 }")]
        [TestCase("const", "{ v: i }", "{ v: 0 }")]
        [TestCase("var", "[i]", "[0]")]
        [TestCase("let", "[i]", "[0]")]
        [TestCase("const", "[i]", "[0]")]
        public void Bug482UnreachableDestructuringInitializers(string declaration, string binding, string initializer)
        {
            foreach (var exit in new[] { "return i", "throw i", "break", "continue" })
            {
                var source = "function f() { while (g()) { " + exit + "; " + declaration + " " + binding + " = " + initializer + "; use(i); } }";
                var result = Uglify.Js(source);
                Assert.That(result.HasErrors, Is.False, source);
                Assert.That(result.Code, Does.Not.Match(@"(?:let|var|const)(?:\{[^}]*\}|\[[^\]]*\])(?=[;}])"), source);
                AssertMinifiedReparses(result.Code);
            }
        }

        [TestCase("const")]
        [TestCase("let")]
        [TestCase("var")]
        public void Bug482UnusedYield(string declaration)
        {
            foreach (var prefix in new[] { "", "async " })
            {
                AssertMinified(prefix + "function* gen() { " + declaration + " ignored = yield \"first\"; yield \"second\"; }",
                    prefix + "function*gen(){" + declaration + " n=yield\"first\";yield\"second\"}");
                AssertMinified(prefix + "function* gen() { " + declaration + " ignored = yield* [1, 2]; yield 3; }",
                    prefix + "function*gen(){" + declaration + " n=yield*[1,2];yield 3}");
            }
        }

        [Test]
        public void Bug482SuspensionExpressions()
        {
            AssertMinified("async function f() { const ignored = await 1; return 2; }",
                "async function f(){const n=await 1;return 2}");
            AssertMinified("function* gen() { return (yield 1) === true; }",
                "function*gen(){return(yield 1)===!0}");
        }

        [Test]
        public void Bug482NullEquality()
        {
            AssertMinified("function f() { var debug = false; return debug == null ? \"unset\" : \"set\"; } console.log(f(), null == 0, null == \"\", null != 0);",
                "function f(){return\"set\"}console.log(f(),!1,!1,!0)");
            AssertMinified("console.log(null == false, false == null, null != false, null == null, null != null, null == undefined, null != undefined, null == void 0);",
                "console.log(!1,!1,!0,!0,!1,null==undefined,null!=undefined,null==void 0)");
            AssertMinified("console.log(0 == null, \"\" == null, 0 != null, null == 1, null == true, null == \"0\");",
                "console.log(!1,!1,!0,!1,!1,!1)");
        }

        [Test]
        public void Bug482StrictGetSetMethods()
        {
            AssertMinifiedReparses("\"use strict\"; const o = {}; Object.defineProperty(o, \"p\", { get() { return 1; }, set(v) {} });");
            AssertMinifiedReparses("\"use strict\"; const o = { get p() { return 1; }, set p(v) {} };");
            AssertMinifiedReparses("export const o = { get() { return 1; }, set(v) {} };");
        }

        [Test]
        public void Bug482UnboundMethodCall()
        {
            AssertMinified("\"use strict\"; const o = { m() { return this === o; } }; console.log((0, o.m)());",
                "\"use strict\";const o={m(){return this===o}};console.log((0,o.m)())");
            AssertMinified("(0, o[key])();", "(0,o[key])()");
            AssertMinified("(0, 1, o.m)();", "(0,o.m)()");
            AssertMinified("(0, eval)(source);", "(0,eval)(source)");
            AssertMinified("consume((0, o.m));", "consume(o.m)");
        }

        [TestCase("for ([a, b] of rows) use(a, b);", "for([a,b]of rows)use(a,b)")]
        [TestCase("for ({ id, name } of rows) use(id, name);", "for({id,name}of rows)use(id,name)")]
        [TestCase("for (o.k of [5]);", "for(o.k of[5]);")]
        [TestCase("for (o[key] of values) use(o);", "for(o[key]of values)use(o)")]
        [TestCase("for ([a] in obj) use(a);", "for([a]in obj)use(a)")]
        [TestCase("for (o.k in obj) use(o);", "for(o.k in obj)use(o)")]
        [TestCase("for (x of xs) use(x);", "for(x of xs)use(x)")]
        [TestCase("for ([a = fallback()] of rows) use(a);", "for([a=fallback()]of rows)use(a)")]
        [TestCase("for (o.k = 0; o.k < 2; o.k++) use(o.k);", "for(o.k=0;o.k<2;o.k++)use(o.k)")]
        [TestCase("async function f() { for await (o.k of rows) use(o.k); }", "async function f(){for await(o.k of rows)use(o.k)}")]
        public void Bug486ForOfAssignmentTargets(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [Test]
        public void Bug486ClassStaticBlocks()
        {
            AssertMinified("class A { static x = 1; static { A.y = A.x + 1; } } console.log(A.y);",
                "class A{static x=1;static{A.y=A.x+1}}console.log(A.y)");
            AssertMinified("class A { static {} static { var value = 1; this.x = () => value; } static { let value = 2; this.y = () => value; } }",
                "class A{static{}static{var n=1;this.x=()=>n}static{let n=2;this.y=()=>n}}");
            AssertMinifiedReparses("class A extends B { static { this.x = super.x; } method() { return this.x; } }");
            AssertMinified("class A { static { function value() { return 1; } this.x = value(); } }",
                "class A{static{function n(){return 1}this.x=n()}}");
            AssertMinified("class A { static { var value = 1; } static { use(typeof value); } }",
                "class A{static{}static{use(typeof value)}}");
        }

        [TestCase("let")]
        [TestCase("const")]
        public void Bug486UnusedLabelPreservesLexicalScope(string declaration)
        {
            AssertMinified("function f(log) { L: { " + declaration + " a = 1; log.push(() => a); } " + declaration + " b = 2; log.push(() => b); return log.map(g => g()); } console.log(f([]));",
                "function f(n){{" + declaration + " t=1;n.push(()=>t)}" + declaration + " t=2;return n.push(()=>t),n.map(n=>n())}console.log(f([]))");
        }

        [TestCase("function f(a, b = log.push('default')) { log.push('body'); }", "function f(n,t=log.push(\"default\")){log.push(\"body\")}")]
        [TestCase("async function f(a, b = log.push('default')) { log.push('body'); }", "async function f(n,t=log.push(\"default\")){log.push(\"body\")}")]
        [TestCase("const o = { f(a, b = log.push('default')) { log.push('body'); } };", "const o={f(n,t=log.push(\"default\")){log.push(\"body\")}}")]
        [TestCase("function f(a, b = 1) { log.push('body'); }", "function f(){log.push(\"body\")}")]
        [TestCase("function f(a, b = log.push('default'), c = 1) { log.push('body'); }", "function f(n,t=log.push(\"default\")){log.push(\"body\")}")]
        [TestCase("function f(a = o.value) {}", "function f(n=o.value){}")]
        [TestCase("const f = (a = log.push('default')) => log.push('body');", "const f=(n=log.push(\"default\"))=>log.push(\"body\")")]
        public void Bug486UnusedParameterDefaults(string source, string expected)
        {
            AssertMinified(source, expected);
        }

        [TestCase("console.log((o?.a).b);", "console.log((o?.a).b)")]
        [TestCase("console.log((o?.a)[key]);", "console.log((o?.a)[key])")]
        [TestCase("(o?.a)();", "(o?.a)()")]
        [TestCase("console.log((o?.a.b).c);", "console.log((o?.a.b).c)")]
        [TestCase("console.log(((o?.a)).b);", "console.log((o?.a).b)")]
        [TestCase("console.log((o?.[key]).b);", "console.log((o?.[key]).b)")]
        [TestCase("console.log((o.a?.()).b);", "console.log((o.a?.()).b)")]
        [TestCase("(t?.tag)`x`;", "(t?.tag)`x`")]
        [TestCase("console.log(o?.a.b);", "console.log(o?.a.b)")]
        public void Bug486OptionalChainParentheses(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase(@"console.log(tag`a\x41`);", @"console.log(tag`a\x41`)")]
        [TestCase(@"tag`\01`;", @"tag`\01`")]
        [TestCase(@"tag`a\x41${value}\u0042`;", @"tag`a\x41${value}\u0042`")]
        [TestCase(@"obj.tag`a\x41`;", @"obj.tag`a\x41`")]
        [TestCase(@"(tag)`a\x41`;", @"tag`a\x41`")]
        [TestCase(@"String.raw`a\x41`;", @"String.raw`a\x41`")]
        public void Bug486TaggedTemplateRawText(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("var f", "var f=()=>{console.log(1)};(()=>{console.log(2)})()")]
        [TestCase("window.foo", "window.foo=()=>{console.log(1)};(()=>{console.log(2)})()")]
        public void Bug487ArrowBlockFollowedByIife(string target, string expected)
        {
            var source = target + " = () => { console.log(1) }\n(() => { console.log(2) })();";
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("()")]
        [TestCase("value")]
        [TestCase("(value)")]
        [TestCase("async ()")]
        [TestCase("async value")]
        [TestCase("async (value)")]
        public void Bug487ArrowBlockAutomaticSemicolon(string parameters)
        {
            foreach (var target in new[] { "var f", "let f", "const f", "window.foo" })
            {
                foreach (var separator in new[] { "\n", "\r\n", "/*\n*/" })
                {
                    var assignment = target + " = " + parameters + " => { console.log(1) }";
                    var iife = "(() => { console.log(2) })();";
                    var expected = Uglify.Js(assignment + ";" + iife);
                    Assert.That(expected.HasErrors, Is.False);
                    AssertMinified(assignment + separator + iife, expected.Code);
                }
            }
        }

        [TestCase("var f = (() => { console.log(1) })\n(() => { console.log(2) })();", "var f=(()=>{console.log(1)})(()=>{console.log(2)})()")]
        [TestCase("var f = () => g\n(h)();", "var f=()=>g(h)()")]
        [TestCase("var f = () => ({ m: g })\n.m();", "var f=()=>({m:g}).m()")]
        [TestCase("var f = (() => { console.log(1) }).call(null);", "var f=(()=>{console.log(1)}).call(null)")]
        public void Bug487ArrowExpressionContinuations(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("var C = class extends (a ? B : D) {};", "var C=class extends(a?B:D){}")]
        [TestCase("var C = class extends (a || B) {};", "var C=class extends(a||B){}")]
        [TestCase("var C = class extends (a, B) {};", "var C=class extends(a,B){}")]
        [TestCase("var C = class extends (() => {}) {};", "var C=class extends(()=>{}){}")]
        [TestCase("var C = class extends (-a) {};", "var C=class extends(-a){}")]
        [TestCase("var C = class extends (-1) {};", "var C=class extends(-1){}")]
        [TestCase("var C = class extends (1 - 2) {};", "var C=class extends(-1){}")]
        [TestCase("var C = class extends (-0) {};", "var C=class extends(-0){}")]
        [TestCase("var C = class extends (-Infinity) {};", "var C=class extends(-Infinity){}")]
        [TestCase("var C = class extends (a.b()) {};", "var C=class extends a.b(){}")]
        [TestCase("var C = class extends (new A) {};", "var C=class extends new A{}")]
        [TestCase("var C = class extends (class {}) {};", "var C=class extends class{}{}")]
        [TestCase("for (class extends (a ? b : c) {}, (d in e); ; ) {}", "for(class extends(a?b:c){},(d in e);;);")]
        public void ClassHeritageKeepsRequiredParens(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("var C = class { y = (a, b) };", "var C=class{y=(a,b);}")]
        [TestCase("var C = class { static y = (a, b) };", "var C=class{static y=(a,b);}")]
        [TestCase("var C = class { #y = (a, b); m() { return this.#y } };", "var C=class{#y=(a,b);m(){return this.#y}}")]
        [TestCase("for (class { y = (a, b) }, (d in e); ; ) {}", "for(class{y=(a,b);},(d in e);;);")]
        [TestCase("({ a = (b, c) } = d);", "({a=(b,c)}=d)")]
        [TestCase("var { a = (b, c) } = d;", "var{a=(b,c)}=d")]
        [TestCase("var [a = (b, c)] = d;", "var[a=(b,c)]=d")]
        [TestCase("export default (a, b);", "export default(a,b)")]
        public void CommaInitializerKeepsParens(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("function* g() { return (yield) ? b : c }", "function*g(){return(yield)?b:c}")]
        [TestCase("function* g() { return (yield a) ? b : c }", "function*g(){return(yield a)?b:c}")]
        [TestCase("function* g() { return (yield* a) ? b : c }", "function*g(){return(yield*a)?b:c}")]
        [TestCase("function* g() { return a ? yield b : yield c }", "function*g(){return a?yield b:yield c}")]
        public void YieldConditionKeepsParens(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("var f = ({ a: b = 1 }) => b;", "var f=({a:n=1})=>n")]
        [TestCase("var f = ({ a: b = [], c }) => b + c;", "var f=({a:n=[],c:t})=>n+t")]
        [TestCase("var f = ([a = 1, b = 2]) => a + b;", "var f=([n=1,t=2])=>n+t")]
        [TestCase("var f = ({ a: { b } = {} }) => b;", "var f=({a:{b:n}={}})=>n")]
        [TestCase("var f = ({ a: [b = 1] = [] }) => b;", "var f=({a:[n=1]=[]})=>n")]
        [TestCase("var f = ({ a: b = 1, ...c } = {}) => b + c;", "var f=({a:n=1,...t}={})=>n+t")]
        [TestCase("var f = (a, { b: c = a } = {}) => c;", "var f=(n,{b:t=n}={})=>t")]
        [TestCase("var f = ({ a: b = (1, 2) }) => b;", "var f=({a:n=(1,2)})=>n")]
        [TestCase("var f = ({ a: b = ({ c: d = 1 }) => d }) => b;", "var f=({a:n=({c:n=1})=>n})=>n")]
        [TestCase("var f = async ({ a: b = 1 }) => b;", "var f=async({a:n=1})=>n")]
        [TestCase("var f = ({ a: b = 1, c: d = b }) => d;", "var f=({a:n=1,c:t=n})=>t")]
        [TestCase("var f = ([a = 1, b = a]) => b;", "var f=([n=1,t=n])=>t")]
        [TestCase("var f = ([a = (1, 2)]) => a;", "var f=([n=(1,2)])=>n")]
        [TestCase("var f = ([...[a = 1]]) => a;", "var f=([...[n=1]])=>n")]
        [TestCase("var f = (...[a = 1]) => a;", "var f=(...[n=1])=>n")]
        [TestCase("var f = ({ a: b = c = 1 }) => b;", "var f=({a:n=c=1})=>n")]
        [TestCase("var f = ({ a: b = 1, c = 2 }) => b + c;", "var f=({a:n=1,c:t=2})=>n+t")]
        [TestCase("\"use strict\"; var f = ({ a: b = 1, a: c = 2 }) => b + c;", "\"use strict\";var f=({a:n=1,a:t=2})=>n+t")]
        [TestCase("var f = ({ a: [b = 1, ,] = [] }) => b;", "var f=({a:[n=1]=[]})=>n")]
        [TestCase("function g(key) { return ({ [key]: b = 1 }) => b; }", "function g(n){return({[n]:t=1})=>t}")]
        [TestCase("var f = (k) => ({ [k]: b = 1 }) => b;", "var f=n=>({[n]:t=1})=>t")]
        [TestCase("var f = ({ a: b = sideEffect() }) => 1;", "var f=({a:n=sideEffect()})=>1")]
        [TestCase("var f = ([a = sideEffect()]) => 1;", "var f=([n=sideEffect()])=>1")]
        [TestCase("var f = ({ a: b = sideEffect() } = {}) => 1;", "var f=({a:n=sideEffect()}={})=>1")]
        [TestCase("var f = (x, { a: b = sideEffect() }) => x;", "var f=(n,{a:t=sideEffect()})=>n")]
        [TestCase("var f = ({ [sideEffect()]: b }) => 1;", "var f=({[sideEffect()]:n})=>1")]
        [TestCase("function f({ a: b = sideEffect() }) { return 1; }", "function f({a:n=sideEffect()}){return 1}")]
        public void ArrowParameterPatternKeepsDefaults(string source, string expected)
        {
            AssertMinified(source, expected);
            AssertMinifiedReparses(source);
        }

        [TestCase("var f = ({ a: b.c = 1 }) => b;")]
        [TestCase("var f = ({ a: b += 1 }) => b;")]
        [TestCase("var f = ({ a: b ??= 1 }) => b;")]
        [TestCase("var f = ([a.b = 1]) => a;")]
        [TestCase("var f = (...a = []) => a;")]
        [TestCase("var f = ([...a = 1]) => a;")]
        [TestCase("var f = ({ ...a = 1 }) => a;")]
        [TestCase("var f = ([...a.b]) => a;")]
        [TestCase("var f = ({ ...a.b }) => a;")]
        [TestCase("var f = ({ a: = 1 }) => 1;")]
        [TestCase("var f = ([ = 1 ]) => 1;")]
        [TestCase("var f = ({ a: }) => 1;")]
        [TestCase("var f = ( = 1 ) => 1;")]
        [TestCase("var f = ({ a() {} }) => 1;")]
        [TestCase("var f = ({ a: (b) = 1 }) => b;")]
        [TestCase("var f = ([(a) = 1]) => a;")]
        [TestCase("var f = ({ a: (b = 1) }) => b;")]
        [TestCase("var f = ({ a: b = 1, c: b = 2 }) => b;")]
        public void ArrowParameterPatternRejectsInvalidTargets(string source)
        {
            Assert.That(Uglify.Js(source).HasErrors, Is.True);
        }

        [TestCase("var f = () => {}()")]
        [TestCase("window.foo = () => {}(() => {})()")]
        [TestCase("var f = async value => {}()")]
        [TestCase("var f = () => {}/* comment */()")]
        public void Bug487UnparenthesizedArrowCallOnSameLine(string source)
        {
            Assert.That(Uglify.Js(source).HasErrors, Is.True);
        }

        [Test]
        public void ManyTopLevelVarDeclarationsScaleLinearly()
        {
            // Warm up JIT
            Uglify.Js("var a0=1;var a1=1;");

            string GenerateVars(int count)
            {
                var sb = new StringBuilder(count * 12);
                for (var i = 0; i < count; i++)
                {
                    sb.Append("var a").Append(i).Append("=1;");
                }
                return sb.ToString();
            }

            long Measure(int count)
            {
                var source = GenerateVars(count);
                var sw = Stopwatch.StartNew();
                var result = Uglify.Js(source);
                sw.Stop();
                Assert.That(result.HasErrors, Is.False,
                    () => "Uglify errors:\n" + string.Join("\n", result.Errors));
                Assert.That(result.Code, Does.StartWith("var a0=1,a1=1,"));
                Assert.That(result.Code, Does.EndWith($",a{count - 1}=1"));
                return sw.ElapsedMilliseconds;
            }

            var t400 = Measure(400);
            var t800 = Measure(800);
            var t1600 = Measure(1600);
            var t5000 = Measure(5000);

            TestContext.Out.WriteLine($"400 vars: {t400} ms, 800 vars: {t800} ms, 1600 vars: {t1600} ms, 5000 vars: {t5000} ms");

            Assert.That(t1600, Is.LessThan(1000),
                $"Expected 1600 var declarations to minify quickly, but took {t1600} ms (400: {t400} ms, 800: {t800} ms)");
            Assert.That(t5000, Is.LessThan(2000),
                $"Expected 5000 var declarations to minify quickly, but took {t5000} ms");
        }

        [Test]
        public void ManyDeclarationVariantsScaleLinearly()
        {
            // Warm up JIT
            Uglify.Js("var a0=1;let b0=1;const c0=1;");

            const int count = 2000;

            void AssertFast(string label, string source, string expectedPrefix = null)
            {
                var sw = Stopwatch.StartNew();
                var result = Uglify.Js(source);
                sw.Stop();
                TestContext.Out.WriteLine($"{label} ({source.Length} bytes): {sw.ElapsedMilliseconds} ms");
                Assert.That(result.HasErrors, Is.False,
                    () => $"{label} errors:\n" + string.Join("\n", result.Errors));
                if (expectedPrefix != null)
                {
                    Assert.That(result.Code, Does.StartWith(expectedPrefix), label);
                }
                Assert.That(sw.ElapsedMilliseconds, Is.LessThan(2000),
                    $"{label} took {sw.ElapsedMilliseconds} ms");
            }

            // 1. Single comma-separated var with initializers
            var sb = new StringBuilder();
            sb.Append("var ");
            for (var i = 0; i < count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('a').Append(i).Append("=1");
            }
            sb.Append(';');
            AssertFast("Single var with initializers", sb.ToString(), "var a0=1,a1=1,");

            // 2. Many uninitialized var statements
            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("var a").Append(i).Append(';');
            AssertFast("Uninitialized var statements", sb.ToString(), "var a0,a1,");

            // 3. Many duplicate initialized var statements
            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("var a=1;");
            AssertFast("Duplicate initialized vars", sb.ToString(), "var a=1,a=1,");

            // 4. Many let and const statements
            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("let a").Append(i).Append("=1;");
            AssertFast("Adjacent let statements", sb.ToString(), "let a0=1,a1=1,");

            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("const a").Append(i).Append("=1;");
            AssertFast("Adjacent const statements", sb.ToString(), "const a0=1,a1=1,");

            // 5. Many export var statements
            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("export var a").Append(i).Append("=1;");
            AssertFast("Adjacent export var statements", sb.ToString(), "export var a0=1,a1=1,");

            // 6. Non-adjacent var statements with initializers and without initializers (RelocateVar)
            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("var a").Append(i).Append("=1;f();");
            AssertFast("Non-adjacent initialized vars", sb.ToString(), "var a0=1,a1,");

            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("var a").Append(i).Append(";f();");
            AssertFast("Non-adjacent uninitialized vars", sb.ToString(), "var a0,a1,");

            // 7. Many var declarations followed by for(var i=0;...) (InsertAt(0, existingVar))
            sb.Clear();
            for (var i = 0; i < count; i++) sb.Append("var a").Append(i).Append("=1;");
            sb.Append("for(var i=0;i<10;i++)f(i);");
            AssertFast("Vars merged into for-initializer", sb.ToString(), "for(var a0=1,a1=1,");

            // 8. Many unused local vars inside a function (AnalyzeNonGlobalScope batch removal)
            sb.Clear();
            sb.Append("function f(){");
            for (var i = 0; i < count; i++) sb.Append("var a").Append(i).Append("=1;");
            sb.Append('}');
            AssertFast("Unused local vars in function", sb.ToString(), "function f(){}");

            // 9. Block scope with many let and var declarations (VarDeclaredName index + AutoRenameFields)
            sb.Clear();
            sb.Append("function f(){{");
            for (var i = 0; i < count; i++) sb.Append("let l").Append(i).Append('=').Append(i).Append(';');
            for (var i = 0; i < count; i++) sb.Append("var v").Append(i).Append('=').Append(i).Append(';');
            sb.Append("use(l0,v0);}}");
            AssertFast("Block scope with many let and var", sb.ToString());
        }

        [Test]
        public void LargeVarDeclarationDuplicateHandlingPreservesSemantics()
        {
            // Exceed DuplicateIndexThreshold (>16) and RemoveDuplicateVar threshold (>8)
            var prefix = new StringBuilder();
            for (var i = 0; i < 20; i++)
            {
                prefix.Append("var p").Append(i).Append('=').Append(i).Append(';');
            }

            var expectedPrefix = new StringBuilder("var ");
            for (var i = 0; i < 20; i++)
            {
                if (i > 0) expectedPrefix.Append(',');
                expectedPrefix.Append('p').Append(i).Append('=').Append(i);
            }

            // Uninitialized before initialized -> drops uninitialized
            AssertMinified(prefix + "var dup; var dup = 1; var dup;", expectedPrefix + ",dup=1");

            // Multiple initializers preserved, trailing/leading uninitialized dropped
            AssertMinified(prefix + "var dup; var dup = 1; var dup; var dup = 2; var dup;", expectedPrefix + ",dup=1,dup=2");

            // Duplicate uninitialized collapses to one
            AssertMinified(prefix + "var dup; var other = 5; var dup;", expectedPrefix + ",other=5,dup");

            // Uninitialized before destructuring pattern binding same name -> uninitialized dropped
            AssertMinified(prefix + "var dup; var { dup } = obj;", expectedPrefix + ",{dup}=obj");

            // Uninitialized after destructuring pattern binding same name -> kept (matches existing behavior)
            AssertMinified(prefix + "var { dup } = obj; var dup;", expectedPrefix + ",{dup}=obj,dup");
        }

        [Test]
        public void DeeplyNestedJavaScriptDoesNotStackOverflow()
        {
            const int depth = 10000;
            var cases = new[]
            {
                // Parenthesized expressions (advisory PoC)
                new string('(', depth) + "1" + new string(')', depth),
                // Larger parenthesized expressions (N=100000)
                new string('(', 100000) + "1" + new string(')', 100000),
                // Array literals
                new string('[', depth) + "1" + new string(']', depth),
                // Object literals
                "(" + string.Concat(Enumerable.Repeat("{a:", depth)) + "1" + new string('}', depth) + ")",
                // Nested functions
                string.Concat(Enumerable.Repeat("function f(){", depth)) + "return 1" + new string('}', depth),
                // Nested arrow functions
                string.Concat(Enumerable.Repeat("()=>", depth)) + "1",
                // Nested function calls
                string.Concat(Enumerable.Repeat("f(", depth)) + "1" + new string(')', depth),
                // Nested blocks
                new string('{', depth) + "1" + new string('}', depth),
                // Nested if statements
                string.Concat(Enumerable.Repeat("if(a)", depth)) + "1;",
                // Nested unary operators
                new string('!', depth) + "1",
                // Nested conditional expressions
                string.Concat(Enumerable.Repeat("a?1:", depth)) + "2",
                // Nested template literals
                string.Concat(Enumerable.Repeat("`${", depth)) + "1" + string.Concat(Enumerable.Repeat("}`", depth)),
                // Nested array destructuring binding
                "let " + new string('[', depth) + "x" + new string(']', depth) + "=y;",
                // Nested object destructuring binding
                "let " + string.Concat(Enumerable.Repeat("{a:", depth)) + "x" + new string('}', depth) + "=y;",
                // Nested class extends heritage
                "var c=" + string.Concat(Enumerable.Repeat("class extends ", depth)) + "Object" + string.Concat(Enumerable.Repeat("{}", depth)) + ";",
            };

            foreach (var js in cases)
            {
                var result = Uglify.Js(js);
                Assert.That(result.HasErrors, Is.True);
                Assert.That(result.Errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True,
                    () => "Expected NestingDepthExceeded error, got: " + string.Join("; ", result.Errors));
            }

            // Also verify Module, Expression, and EventHandler source modes
            var deepParens = new string('(', depth) + "1" + new string(')', depth);
            foreach (var mode in new[] { JavaScriptSourceMode.Module, JavaScriptSourceMode.Expression, JavaScriptSourceMode.EventHandler })
            {
                var result = Uglify.Js(deepParens, new CodeSettings { SourceMode = mode });
                Assert.That(result.HasErrors, Is.True, mode.ToString());
                Assert.That(result.Errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True, mode.ToString());
            }
        }

        [TestCase("BinaryChain")]
        [TestCase("MemberChain")]
        [TestCase("CallChain")]
        [TestCase("IndexChain")]
        [TestCase("ExponentChain")]
        [TestCase("AssignmentChain")]
        [TestCase("NewChain")]
        [TestCase("OptionalMemberChain")]
        [TestCase("TaggedTemplateChain")]
        [TestCase("LeftNestedParenBinaryChain")]
        [TestCase("ComputedPropertyBinaryChain")]
        public void DeeplyChainedJavaScriptDoesNotStackOverflow(string kind)
        {
            const int length = 30000;
            var sb = new StringBuilder();
            switch (kind)
            {
                case "BinaryChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append("+a");
                    sb.Append(';');
                    break;
                case "MemberChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append(".b");
                    sb.Append(';');
                    break;
                case "CallChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append("()");
                    sb.Append(';');
                    break;
                case "IndexChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append("[0]");
                    sb.Append(';');
                    break;
                case "ExponentChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append("**a");
                    sb.Append(';');
                    break;
                case "AssignmentChain":
                    for (var i = 0; i < length; i++) sb.Append("a=");
                    sb.Append("1;");
                    break;
                case "NewChain":
                    sb.Append("var x=");
                    for (var i = 0; i < length; i++) sb.Append("new ");
                    sb.Append("a;");
                    break;
                case "OptionalMemberChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append("?.b");
                    sb.Append(';');
                    break;
                case "TaggedTemplateChain":
                    sb.Append("var x=a");
                    for (var i = 0; i < length; i++) sb.Append("`x`");
                    sb.Append(';');
                    break;
                case "LeftNestedParenBinaryChain":
                    // 100 nested parens, each adding a 100-term binary chain: parser recursion <= 100
                    // and each local chain <= 100, yet combined AST depth would be > 10,000.
                    sb.Append("var x=");
                    sb.Append('(', 100);
                    sb.Append('a');
                    for (var i = 0; i < 100; i++)
                    {
                        for (var j = 0; j < 100; j++) sb.Append("+a");
                        sb.Append(')');
                    }
                    sb.Append(';');
                    break;
                case "ComputedPropertyBinaryChain":
                    sb.Append("var x={[a");
                    for (var i = 0; i < 100; i++)
                    {
                        sb.Insert(8, '(');
                    }
                    for (var i = 0; i < 100; i++)
                    {
                        for (var j = 0; j < 100; j++) sb.Append("+a");
                        sb.Append(')');
                    }
                    sb.Append("]:1};");
                    break;
                default:
                    Assert.Fail($"Unknown case: {kind}");
                    break;
            }

            var result = Uglify.Js(sb.ToString());
            Assert.That(result.HasErrors, Is.True);
            Assert.That(result.Errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True,
                () => "Expected NestingDepthExceeded error, got: " + string.Join("; ", result.Errors));
        }

        [Test]
        public void ModerateJavaScriptNestingStillSucceedsAndParserRecoversAfterDepthError()
        {
            AssertMinified(new string('(', 50) + "1" + new string(')', 50), "1");
            AssertMinified(new string('[', 50) + "1" + new string(']', 50), new string('[', 50) + "1" + new string(']', 50));

            // Reusing the same JSParser instance after hitting max nesting depth must cleanly parse subsequent JS
            var parser = new JSParser();
            var errors = new List<UglifyError>();
            parser.CompilerError += (sender, args) => errors.Add(args.Error);

            var tooDeep = new string('(', 500) + "1" + new string(')', 500);
            var failedBlock = parser.Parse(tooDeep);
            Assert.That(failedBlock, Is.Null);
            Assert.That(errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True);

            errors.Clear();
            var recoveredBlock = parser.Parse("var x = 1 + 2;");
            Assert.That(recoveredBlock, Is.Not.Null);
            Assert.That(errors, Is.Empty);

            // Moderate binary/member/call chains and long comma sequences still succeed
            var moderateAdd = "var x=a" + string.Concat(Enumerable.Repeat("+a", 700)) + ";";
            AssertDoesNotThrow(moderateAdd);
            var moderateMember = "var x=a" + string.Concat(Enumerable.Repeat(".b", 50)) + ";";
            AssertDoesNotThrow(moderateMember);
            var deepObject = "var o=" + string.Concat(Enumerable.Repeat("{a:", 200)) + "1" + new string('}', 200) + ";";
            AssertDoesNotThrow(deepObject);
            var longComma = "f(" + string.Join(",", Enumerable.Repeat("a", 1000)) + ");";
            AssertDoesNotThrow(longComma);
            var longCommaExpr = string.Join(",", Enumerable.Repeat("a()", 1000)) + ";";
            AssertDoesNotThrow(longCommaExpr);

            // Parser also recovers cleanly after hitting chain depth limit
            errors.Clear();
            var tooLongChain = "var x=a" + string.Concat(Enumerable.Repeat("+a", 1500)) + ";";
            Assert.That(parser.Parse(tooLongChain), Is.Null);
            Assert.That(errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True);

            errors.Clear();
            Assert.That(parser.Parse("var y = 1 + 2;"), Is.Not.Null);
            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void ConfigurableJavaScriptDepthLimitsAreRespected()
        {
            var chain50 = "var x=a" + string.Concat(Enumerable.Repeat("+a", 50)) + ";";
            var restrictedAst = Uglify.Js(chain50, new CodeSettings { MaxAstDepth = 20 });
            Assert.That(restrictedAst.HasErrors, Is.True);
            Assert.That(restrictedAst.Errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True);

            var chain1200 = "var x=a" + string.Concat(Enumerable.Repeat("+a", 1200)) + ";";
            Assert.That(Uglify.Js(chain1200).HasErrors, Is.True);
            var raisedAst = Uglify.Js(chain1200, new CodeSettings { MaxAstDepth = 1500 });
            Assert.That(raisedAst.HasErrors, Is.False,
                () => "Unexpected errors: " + string.Join("; ", raisedAst.Errors));

            var parens50 = new string('(', 50) + "1" + new string(')', 50);
            var restrictedNesting = Uglify.Js(parens50, new CodeSettings { MaxNestingDepth = 20 });
            Assert.That(restrictedNesting.HasErrors, Is.True);
            Assert.That(restrictedNesting.Errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True);

            var parens300 = new string('(', 300) + "1" + new string(')', 300);
            Assert.That(Uglify.Js(parens300).HasErrors, Is.True);
            var raisedNesting = Uglify.Js(parens300, new CodeSettings { MaxNestingDepth = 400 });
            Assert.That(raisedNesting.HasErrors, Is.False,
                () => "Unexpected errors: " + string.Join("; ", raisedNesting.Errors));

            // Non-positive values fall back to safe defaults
            var fallback = Uglify.Js(chain1200, new CodeSettings { MaxAstDepth = 0, MaxNestingDepth = -5 });
            Assert.That(fallback.HasErrors, Is.True);
            Assert.That(fallback.Errors.Any(e => e.ErrorNumber == (int)JSError.NestingDepthExceeded), Is.True);

            // Clone preserves both properties
            var original = new CodeSettings { MaxNestingDepth = 333, MaxAstDepth = 1444 };
            var cloned = original.Clone();
            Assert.That(cloned.MaxNestingDepth, Is.EqualTo(333));
            Assert.That(cloned.MaxAstDepth, Is.EqualTo(1444));
        }

        private void AssertMinified(string source, string expected)
        {
            var result = Uglify.Js(source);
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo(expected));
        }

        private void AssertDoesNotThrow(string source)
        {
            var result = Uglify.Js(source);

            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
        }

        private void AssertMinifiedReparses(string source)
        {
            var result = Uglify.Js(source);
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));

            var reparsed = Uglify.Js(result.Code);
            Assert.That(reparsed.HasErrors, Is.False,
                () => "Reparse errors for output:\n" + result.Code + "\n" + string.Join("\n", reparsed.Errors));
        }

        private void AssertNoStrictModeErrors(string source)
        {
            var result = Uglify.Js(source, new CodeSettings { StrictMode = true });
            Assert.That(result.HasErrors, Is.False,
                () => "Uglify errors:\n" + string.Join("\n", result.Errors));
        }
    }
}
