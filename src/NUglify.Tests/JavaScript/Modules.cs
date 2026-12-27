// Modules.cs
//
// Copyright 2013 Microsoft Corporation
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

using NUglify.JavaScript;
using NUglify.Tests.JavaScript.Common;
using NUnit.Framework;

namespace NUglify.Tests.JavaScript
{
    [TestFixture]
    public class Modules
    {
        [Test]
        public void Header()
        {
            TestHelper.Instance.RunTest();
        }

        [Test]
        public void NotModules()
        {
            TestHelper.Instance.RunErrorTest("-unused:keep -ignore:JS1310,JS1135");
        }

        [Test]
        public void Module()
        {
            TestHelper.Instance.RunErrorTest("-unused:keep");
        }

        [Test]
        public void Imports()
        {
            TestHelper.Instance.RunErrorTest("-unused:keep");
        }

        [Test]
        public void ImportRename()
        {
            TestHelper.Instance.RunErrorTest();
        }

        [Test]
        public void Exports()
        {
            TestHelper.Instance.RunErrorTest("-unused:keep");
        }

        [Test]
        public void ExportRename()
        {
            TestHelper.Instance.RunErrorTest();
        }

        [Test]
        public void ExportCombine()
        {
            TestHelper.Instance.RunErrorTest();
        }

        [Test]
        public void NoExportInline()
        {
            // if we analyze the exports of the inline module, we should see that the expected import isn't actually exported
            TestHelper.Instance.RunErrorTest(/*JSError.NoModuleExport*/);
        }

        [Test]
        public void NoExportExternal()
        {
            // if we load the module and check, we should see that the expected import isn't actually exported
            TestHelper.Instance.RunErrorTest(/*JSError.NoModuleExport*/);
        }

        [Test]
        public void ReExport()
        {
            TestHelper.Instance.RunErrorTest(JSError.UndeclaredFunction, JSError.UndeclaredVariable);
        }

        [Test]
        public void BadExport()
        {
            TestHelper.Instance.RunErrorTest(JSError.ExportNotAtModuleLevel);
        }

        [TestCase("export default ;", false)]
        [TestCase("export default ;", true)]
        [TestCase("export default var x = null;", false)]
        [TestCase("export default var x = null;", true)]
        [TestCase("export default var x = null; export default var x = null;", false)]
        [TestCase("export default var x = null; export default var x = null;", true)]
        public void MalformedDefaultExportsReportErrors(string source, bool minify)
        {
            var result = Uglify.Js(source, new CodeSettings
            {
                SourceMode = JavaScriptSourceMode.Module,
                MinifyCode = minify
            });
            Assert.That(result.HasErrors, Is.True, "Malformed exports must report syntax errors without triggering a Debug assertion.");
        }

        // the reordering of var statements must not pull an exported var out of its export statement
        [TestCase("export var a=1;var b=2;log(b);b=3;log(b)", "export var a=1;var n=2;log(n);n=3;log(n)")]
        [TestCase("var b=foo();log(b);export var a=b;var c=foo();log(c)", "var n=foo(),t;log(n);export var a=n;t=foo();log(t)")]
        [TestCase("export var a,b;var c=foo();a=c;b=c", "export var a,b;var n=foo();a=n;b=n")]
        [TestCase("export var a=1;log(a);export var b=2", "export var a=1;log(a);export var b=2")]
        [TestCase("export var{a,b:[c]}=foo();var d=foo();log(d,d)", "export var{a,b:[c]}=foo();var n=foo();log(n,n)")]
        [TestCase("export var a=0;for(var i=0;i<2;i++)a+=i", "export var a=0;for(var n=0;n<2;n++)a+=n")]
        [TestCase("a=1;log(a);export var a;for(var k in foo)a=k", "a=1;log(a);export var a;for(var n in foo)a=n")]
        [TestCase("export var a=1;log(a);var b=foo();log(b,b);var c=foo();log(c,c)", "var n,t;export var a=1;log(a);n=foo();log(n,n);t=foo();log(t,t)")]
        [TestCase("export var a=1;export var b=2", "export var a=1,b=2")]
        [TestCase("export var a=1;var a=foo();log(a);var b=bar();log(b)", "var a,n;export var a=1;a=foo();log(a);n=bar();log(n)")]
        [TestCase("export var a=(function(){var x=foo();log(x);var y=bar();log(y);return x+y})()", "export var a=function(){var t=foo(),n;return log(t),n=bar(),log(n),t+n}()")]
        [TestCase("var local=foo();export var{a:b=local}=bar();var e=baz();log(e)", "var t=foo(),n;export var{a:b=t}=bar();n=baz();log(n)")]
        [TestCase("import{x}from\"mod\";export var a=x;var b=foo();log(b);var c=bar();log(c)", "var n,t;import{x as i}from\"mod\";export var a=i;n=foo();log(n);t=bar();log(t)")]
        [TestCase("export{b};export var a=1;var b=2;log(a);var c=3;log(c)", "var n,t;export var a=1;n=2;log(a);t=3;log(t);export{n as b}")]
        [TestCase("export var n=1;export function f(x){return x+n}", "export function f(t){return t+n}export var n=1")]
        [TestCase("export var n=1;export var f=x=>x+n", "export var n=1,f=t=>t+n")]
        [TestCase("export var n=1;export function f(){var x=foo();return x+n}", "export function f(){var t=foo();return t+n}export var n=1")]
        [TestCase("export let n=1;export function f(x){return x+n}", "export function f(t){return t+n}export let n=1")]
        [TestCase("export const n=1;export function f(x){return x+n}", "export function f(t){return t+n}export const n=1")]
        public void ExportedVarsAreNotMoved(string source, string expected)
        {
            var result = Uglify.Js(source, new CodeSettings { SourceMode = JavaScriptSourceMode.Module });
            Assert.That(result.HasErrors, Is.False, () => string.Join("\n", result.Errors));
            Assert.That(result.Code, Is.EqualTo(expected));
        }

        [Test]
        public void ImportAssign()
        {
            TestHelper.Instance.RunErrorTest(JSError.AssignmentToConstant);
        }

        //[Test]
        //public void NoExportExternal_flatten()
        //{
        //    TestHelper.Instance.RunErrorTest("-imports:flatten", JSError.NoModuleExport);
        //}

        //[Test]
        //public void CircularExternal()
        //{
        //    TestHelper.Instance.RunErrorTest("-imports:flatten");
        //}
    }
}
