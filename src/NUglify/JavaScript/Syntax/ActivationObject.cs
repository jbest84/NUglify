// activationobject.cs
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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUglify.Helpers;
using NUglify.JavaScript.Visitors;

namespace NUglify.JavaScript.Syntax
{
    public abstract class ActivationObject
    {
        #region private fields

        bool m_useStrict;//= false;
        bool m_isKnownAtCompileTime;
        readonly NameDeclarationSet m_varDeclaredNames;
        readonly NameDeclarationSet m_lexicallyDeclaredNames;

        #endregion

        #region internal properties

        /// <summary>
        /// Gets or sets a boolean value for whether this is an existing scope or a new one
        /// generated during the current run.
        /// </summary>
        internal bool Existing { get; set; }

        #endregion

        #region public properties

        public AstNode Owner { get; set; }

        public bool HasSuperBinding { get; set; }

        public bool UseStrict
        {
            get
            {
                return m_useStrict;
            }
            set
            {
                // can set it to true, but can't set it to false
                if (value)
                {
                    // set our value
                    m_useStrict = value;

                    // and all our child scopes (recursive)
                    foreach (var child in ChildScopes)
                    {
                        child.UseStrict = value;
                    }
                }
            }
        }

        public bool IsKnownAtCompileTime
        {
            get { return m_isKnownAtCompileTime; }
            set 
            { 
                m_isKnownAtCompileTime = value;
                if (!value && Settings.EvalTreatment == EvalTreatment.MakeAllSafe)
                {
                    // are we a function scope?
                    var functionObject = this.Owner as FunctionObject;
                    if (functionObject == null)
                    {
                        // we are not a function, so the parent scope is unknown too
                        if (Parent != null)
                        {
                            Parent.IsKnownAtCompileTime = false;
                        }
                    }
                    else
                    {
                        // we are a function, check to see if the function object is actually
                        // referenced. (we don't want to mark the parent as unknown if this function 
                        // isn't even referenced).
                        if (functionObject.IsReferenced)
                        {
                            Parent.IsKnownAtCompileTime = false;
                        }
                    }
                }
            }
        }

        public ActivationObject Parent { get; private set; }
        public bool IsInWithScope { get; set; }

        public IDictionary<string, JSVariableField> NameTable { get; private set; }

        public IList<ActivationObject> ChildScopes { get; private set; }

        public ICollection<LookupExpression> ScopeLookups { get; private set; }
        public ICollection<INameDeclaration> VarDeclaredNames { get; private set; }
        public ICollection<INameDeclaration> LexicallyDeclaredNames { get; private set; }

        public ICollection<BindingIdentifier> GhostedCatchParameters { get; private set; }
        public ICollection<FunctionObject> GhostedFunctions { get; private set; }

        public string ScopeName { get; set; }
        public ScopeType ScopeType { get; protected set; }

        #endregion

        #region protected properties

        protected CodeSettings Settings { get; private set; }

        #endregion

        protected ActivationObject(ActivationObject parent, CodeSettings codeSettings)
        {
            m_isKnownAtCompileTime = true;
            m_useStrict = false;
            Settings = codeSettings;

            Parent = parent;
            NameTable = new Dictionary<string, JSVariableField>();
            ChildScopes = new List<ActivationObject>();

            // if our parent is a scope....
            if (parent != null)
            {
                // add us to the parent's list of child scopes
                parent.ChildScopes.Add(this);

                // if the parent is strict, so are we
                UseStrict = parent.UseStrict;
            }

            // create the two lists of declared items for this scope
            ScopeLookups = new HashSet<LookupExpression>();
            m_varDeclaredNames = new NameDeclarationSet();
            m_lexicallyDeclaredNames = new NameDeclarationSet();
            VarDeclaredNames = m_varDeclaredNames;
            LexicallyDeclaredNames = m_lexicallyDeclaredNames;

            GhostedCatchParameters = new HashSet<BindingIdentifier>();
            GhostedFunctions = new HashSet<FunctionObject>();
        }

        #region public static methods

        /// <summary>
        /// Delete a binding from its parent pattern
        /// </summary>
        /// <param name="binding">binding to delete</param>
        /// <param name="normalizePattern">true to normalize the parent pattern and possibly delete it if now empty</param>
        /// <returns>true if deleted, otherwise false</returns>
        public static bool DeleteFromBindingPattern(AstNode binding, bool normalizePattern)
        {
            var deleted = false;
            if (binding != null)
            {
                // the parent might be an node list under an array literal, or
                // or a property under an object literal 
                ObjectLiteralProperty property = null;
                VariableDeclaration varDecl;
                var nodeList = binding.Parent as AstNodeList;
                if (nodeList != null && nodeList.Parent is ArrayLiteral)
                {
                    // name under an array literal so if this is the LAST element, we can delete it,
                    // otherwise we have to replace it with a missing constant
                    deleted = nodeList.ReplaceChild(
                        binding,
                        new ConstantWrapper(Missing.Value, PrimitiveType.Other, binding.Context.Clone()));
                }
                else if ((property = binding.Parent as ObjectLiteralProperty) != null)
                {
                    // In object binding patterns with a rest element, earlier properties participate
                    // in the exclusion set for the rest object even if their bound locals are unused.
                    // Keep the property in the pattern so object rest semantics stay intact.
                    // Also keep properties with non-constant computed keys so their side effects run.
                    if (HasObjectRestSibling(property) || HasNonConstantComputedKey(property))
                    {
                        return false;
                    }

                    // delete the property from the list of properties after saving the list of properties for later
                    nodeList = property.Parent as AstNodeList;
                    deleted = property.Parent.ReplaceChild(property, null);
                }
                else if ((varDecl = binding.Parent as VariableDeclaration) != null)
                {
                    // we're at the top -- the empty binding we are deleting is defined within a vardecl.
                    // IF the declaration is not the variable of a for-in statement, and
                    // IF there are other vardecls in the var, and
                    // IF the initializer is null or constant, 
                    // THEN we can delete it. Otherwise we need to leave the empty pattern.
                    var declaration = varDecl.Parent as Declaration;
                    if (declaration != null)
                    {
                        var forIn = declaration.Parent as ForInStatement;
                        if ((forIn == null || forIn.Variable != declaration)
                            && (varDecl.Initializer == null || varDecl.Initializer.IsConstant))
                        {
                            // NOT in a for-in statement and the initializer is constant. We can delete the
                            // vardecl with the empty binding pattern from its parent and then check to see
                            // if the parent is now empty, and delete it if it is.
                            deleted = varDecl.Parent.ReplaceChild(varDecl, null);
                            if (declaration.Count == 0)
                            {
                                // the whole statement is now empty; whack it too
                                declaration.Parent.ReplaceChild(declaration, null);
                            }
                        }
                    }
                }

                if (deleted)
                {
                    var bindingIdentifier = binding as BindingIdentifier;
                    if (bindingIdentifier != null)
                    {
                        // because this is a binding parameter, the binding should be listed
                        // in the field's declarations collection. Remove it, too
                        bindingIdentifier.VariableField.Declarations.Remove(bindingIdentifier);

                        // mark the field as deleted IF there are no more references
                        // or declarations
                        if (!bindingIdentifier.VariableField.IsReferenced
                            && bindingIdentifier.VariableField.Declarations.Count == 0)
                        {
                            bindingIdentifier.VariableField.WasRemoved = true;
                        }
                    }

                    // see if we also want to possibly clean up this pattern, now that we've
                    // removed something from it
                    if (normalizePattern && nodeList != null)
                    {
                        // if this nodelist is the child of an array literal, make sure we remove 
                        // any trailing elisions. 
                        if (nodeList.Parent is ArrayLiteral)
                        {
                            for (var ndx = nodeList.Count - 1; ndx >= 0; --ndx)
                            {
                                var constantWrapper = nodeList[ndx] as ConstantWrapper;
                                if (constantWrapper != null && constantWrapper.Value == Missing.Value)
                                {
                                    nodeList.RemoveAt(ndx);
                                }
                                else
                                {
                                    // no longer an elision; stop iterating
                                    break;
                                }
                            }
                        }

                        if (nodeList.Count == 0)
                        {
                            // the list is now empty!
                            // let's recursively get rid of the parent array or object literal
                            // from ITS binding pattern
                            DeleteFromBindingPattern(nodeList.Parent, normalizePattern);
                        }
                    }
                }
            }

            return deleted;
        }

        static bool HasObjectRestSibling(ObjectLiteralProperty property)
        {
            var propertyList = property?.Parent as AstNodeList;
            if (!(propertyList?.Parent is ObjectLiteral))
            {
                return false;
            }

            foreach (var sibling in propertyList)
            {
                if (sibling is ObjectLiteralProperty siblingProperty
                    && siblingProperty.Value is UnaryExpression unaryExpression
                    && unaryExpression.OperatorToken == JSToken.RestSpread)
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasNonConstantComputedKey(ObjectLiteralProperty property)
        {
            if (property?.Name is ComputedPropertyField computed && computed.ArrayNode?.Elements != null)
            {
                foreach (var element in computed.ArrayNode.Elements)
                {
                    if (element != null && !element.IsConstant)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static void RemoveBinding(AstNode binding)
        {
            // first unhook all the declarations in the binding pattern
            foreach (var boundName in BindingsVisitor.Bindings(binding))
            {
                var variableField = boundName.VariableField;
                if (variableField != null)
                {
                    variableField.Declarations.Remove(boundName);
                }
            }

            // then remove the binding from it's parent and clean up any cascade
            DeleteFromBindingPattern(binding, true);
        }

        #endregion

        #region scope setup methods

        /// <summary>
        /// Set up this scope's fields from the declarations it contains
        /// </summary>
        public abstract void DeclareScope();

        protected void DefineLexicalDeclarations()
        {
            foreach (var lexDecl in LexicallyDeclaredNames)
            {
                // use the function as the field value if its parent is a function
                if (lexDecl.Parent is FunctionObject)
                {
                    DefineField(lexDecl, lexDecl.Parent);
                    continue;
                }

                // Use the class as the field value if its a class
                if (lexDecl.Parent is ClassNode)
                {
                    DefineField(lexDecl, lexDecl.Parent);
                    continue;
                }
                
                DefineField(lexDecl, lexDecl.Parent);
            }
        }

        protected void DefineVarDeclarations()
        {
            foreach (var varDecl in VarDeclaredNames)
            {
                // var-decls are always initialized to null
                DefineField(varDecl, null);
            }
        }

        void DefineField(INameDeclaration nameDecl, AstNode fieldValue)
        {
            var field = this[nameDecl.Name];
            if (nameDecl.IsParameter)
            {
                // function parameters are handled separately, so if this is a parameter declaration,
                // then it must be a catch variable. 
                if (field == null)
                {
                    // no collision - create the catch-error field
                    field = new JSVariableField(FieldType.CatchError, nameDecl.Name, 0, null)
                    {
                        OriginalContext = nameDecl.Context,
                        IsDeclared = true
                    };

                    this.AddField(field);
                }
                else
                {
                    // it's an error to declare anything in the catch scope with the same name as the
                    // error variable
                    field.OriginalContext.HandleError(JSError.DuplicateCatch, true);
                }
            }
            else
            {
                if (field == null)
                {
                    // could be global or local depending on the scope, so let the scope create it.
                    field = this.CreateField(nameDecl.Name, null, 0);
                    field.OriginalContext = nameDecl.Context;
                    field.IsDeclared = true;
                    field.IsFunction = nameDecl.Parent is FunctionObject;
                    field.FieldValue = fieldValue;

                    // if this field is a constant or an import, mark it now as initialize only.
                    // Mozilla const statements will be const => vardecl => node
                    // ES6 const statements will be lexdecl(StatementToken == JSToken.Cont) => vardecl => node
                    // imports can be import => 
                    var parentParent = nameDecl.Parent.IfNotNull(p => p.Parent);
                    LexicalDeclaration lexDeclaration;
                    field.InitializationOnly = parentParent is ConstStatement
                        || ((lexDeclaration = parentParent as LexicalDeclaration) != null && lexDeclaration.StatementToken == JSToken.Const);

                    this.AddField(field);
                }
                else
                {
                    // already defined! 
                    // if this is a lexical declaration, then it's an error because we have two
                    // lexical declarations with the same name in the same scope.
                    if (nameDecl.Parent.IfNotNull(p => p.Parent) is LexicalDeclaration)
                    {
                        nameDecl.Context.HandleError(JSError.DuplicateLexicalDeclaration, true);
                    }

                    if (nameDecl.Initializer != null)
                    {
                        // if this is an initialized declaration, then the var part is
                        // superfluous and the "initializer" is really a lookup assignment. 
                        // So bump up the ref-count for those cases.
                        var nameReference = nameDecl as INameReference;
                        if (nameReference != null)
                        {
                            field.AddReference(nameReference);
                        }
                    }

                    // don't clobber an existing field value with null. For instance, the last 
                    // function declaration is the winner, so always set the value if we have something,
                    // but a var following a function shouldn't reset it to null.
                    if (fieldValue != null)
                    {
                        field.FieldValue = fieldValue;
                    }
                }

                // if this is a field that was declared with an export statement, then we want to set the
                // IsExported flag. Stop if we get to a block, because that means we aren't in an export
                // statement.
                var parent = (AstNode)nameDecl;
                while ((parent = parent.Parent) != null && !(parent is BlockStatement))
                {
                    if (parent is ExportStatement)
                    {
                        field.IsExported = true;
                        break;
                    }
                    else if (parent is ImportStatement)
                    {
                        // import fields cannot be assigned to.
                        field.InitializationOnly = true;
                        break;
                    }
                }
            }

            nameDecl.VariableField = field;
            field.Declarations.Add(nameDecl);

            // if this scope is within a with-statement, or if the declaration was flagged
            // as not being renamable, then mark the field as not crunchable
            if (IsInWithScope || nameDecl.RenameNotAllowed)
            {
                field.CanCrunch = false;
            }
        }

        #endregion

        #region AnalyzeScope functionality

        internal virtual void AnalyzeScope()
        {
            // global scopes override this and don't call the next
            AnalyzeNonGlobalScope();

            // rename fields if we need to
            ManualRenameFields();

            // recurse 
            foreach (var activationObject in ChildScopes)
            {
                activationObject.AnalyzeScope();
            }
        }

        void AnalyzeNonGlobalScope()
        {
            Dictionary<Declaration, HashSet<VariableDeclaration>> deferredRemovals = null;
            foreach (var variableField in NameTable.Values)
            {
                if (variableField.OuterField == null)
                {
                    // not referenced, not generated, and has an original context so not added after the fact.
                    // and we don't care if ghosted, catch-error fields or exports are unreferenced.
                    if (!variableField.IsReferenced
                        && !variableField.IsGenerated
                        && variableField.FieldType != FieldType.CatchError
                        && variableField.FieldType != FieldType.GhostCatch
                        && !variableField.IsExported
                        && variableField.OriginalContext != null)
                    {
                        UnreferencedVariableField(variableField, ref deferredRemovals);
                    }
                    else if (variableField.FieldType == FieldType.Local
                        && variableField.RefCount == 1
                        && this.IsKnownAtCompileTime
                        && Settings.RemoveUnneededCode
                        && Settings.IsModificationAllowed(TreeModifications.RemoveUnusedVariables))
                    {
                        SingleReferenceVariableField(variableField, ref deferredRemovals);
                    }
                }
            }

            FlushDeferredRemovals(deferredRemovals);
        }

        static void RemoveDeclarationItem(
            Declaration declaration,
            VariableDeclaration varDecl,
            ref Dictionary<Declaration, HashSet<VariableDeclaration>> deferredRemovals)
        {
            if (declaration.Count > 16 || (deferredRemovals != null && deferredRemovals.ContainsKey(declaration)))
            {
                if (deferredRemovals == null)
                {
                    deferredRemovals = new Dictionary<Declaration, HashSet<VariableDeclaration>>();
                }

                if (!deferredRemovals.TryGetValue(declaration, out var set))
                {
                    set = new HashSet<VariableDeclaration>();
                    deferredRemovals[declaration] = set;
                }

                set.Add(varDecl);
                return;
            }

            declaration.Remove(varDecl);
            if (declaration.Count == 0)
            {
                declaration.Parent.IfNotNull(p => p.ReplaceChild(declaration, null));
            }
        }

        static void FlushDeferredRemovals(Dictionary<Declaration, HashSet<VariableDeclaration>> deferredRemovals)
        {
            if (deferredRemovals == null || deferredRemovals.Count == 0)
            {
                return;
            }

            foreach (var pair in deferredRemovals)
            {
                var declaration = pair.Key;
                declaration.RemoveWhere(pair.Value);
                if (declaration.Count == 0)
                {
                    declaration.Parent.IfNotNull(p => p.ReplaceChild(declaration, null));
                }
            }

            deferredRemovals.Clear();
        }

        void UnreferencedVariableField(
            JSVariableField variableField,
            ref Dictionary<Declaration, HashSet<VariableDeclaration>> deferredRemovals)
        {
            // see if the value is a function
            var functionObject = variableField.FieldValue as FunctionObject;
            if (functionObject != null)
            {
                UnreferencedFunction(variableField, functionObject);
            }
            else if (variableField.FieldType != FieldType.Argument && !variableField.WasRemoved)
            {
                UnreferencedVariable(variableField, ref deferredRemovals);
            }
        }

        void UnreferencedFunction(JSVariableField variableField, FunctionObject functionObject)
        {
            // TODO: 205
            // if there is no name, then ignore this declaration because it's malformed.
            // (won't be a function expression because those are automatically referenced).
            // also ignore ghosted function fields.
            if (functionObject.Binding != null && variableField.FieldType != FieldType.GhostFunction)
            {
                // if the function name isn't a simple identifier, then leave it there and mark it as
                // not renamable because it's probably one of those darn IE-extension event handlers or something.
                if (JSScanner.IsValidIdentifier(functionObject.Binding.Name))
                {
                    // unreferenced function declaration. fire a warning.
                    var ctx = functionObject.Binding.Context ?? variableField.OriginalContext;
                    ctx.HandleError(JSError.FunctionNotReferenced, false);

                    // hide it from the output if our settings say we can.
                    // we don't want to delete it, per se, because we still want it to 
                    // show up in the scope report so the user can see that it was unreachable
                    // in case they are wondering where it went.
                    // ES6 has the notion of block-scoped function declarations. ES5 says functions can't
                    // be defined inside blocks -- only at the root level of the global scope or function scopes.
                    // so if this is a block scope, don't hide the function, even if it is unreferenced because
                    // of the cross-browser difference.
                    if (this.IsKnownAtCompileTime
                        && Settings.MinifyCode
                        && Settings.RemoveUnneededCode
                        && !(this is BlockScope))
                    {
                        // REMOVE the unreferened function, don't dance around trying to "hide" it
                        //functionObject.HideFromOutput = true;
                        functionObject.Parent.IfNotNull(p => p.ReplaceChild(functionObject, null));
                    }
                }
                else
                {
                    // not a valid identifier name for this function. Don't rename it because it's
                    // malformed and we don't want to mess up the developer's intent.
                    variableField.CanCrunch = false;
                }
            }
        }

        void UnreferencedVariable(
            JSVariableField variableField,
            ref Dictionary<Declaration, HashSet<VariableDeclaration>> deferredRemovals)
        {
            var throwWarning = true;

            // not a function, not an argument, not a catch-arg, not a global.
            // not referenced. If there's a single definition, and it either has no
            // initializer or the initializer is constant, get rid of it. 
            // (unless we aren't removing unneeded code, or the scope is unknown)
            if (variableField.Declarations.Count == 1 && this.IsKnownAtCompileTime)
            {
                BindingIdentifier bindingIdentifier;
                var nameDeclaration = variableField.OnlyDeclaration;
                var varDecl = nameDeclaration.IfNotNull(decl => decl.Parent as VariableDeclaration);
                if (varDecl != null)
                {
                    var declaration = varDecl.Parent as Declaration;
                    if (declaration != null
                        && (varDecl.Initializer == null || varDecl.Initializer.IsConstant))
                    {
                        // if the decl parent is a for-in and the decl is the variable part
                        // of the statement, then just leave it alone. Don't even throw a warning
                        var forInStatement = declaration.Parent as ForInStatement;
                        if (forInStatement != null
                            && declaration == forInStatement.Variable)
                        {
                            // just leave it alone, and don't even throw a warning for it.
                            // TODO: try to reuse some pre-existing variable, or maybe replace
                            // this vardecl with a ref to an unused parameter if this is inside
                            // a function.
                            throwWarning = false;
                        }
                        else if (Settings.RemoveUnneededCode
                            && Settings.IsModificationAllowed(TreeModifications.RemoveUnusedVariables))
                        {
                            variableField.Declarations.Remove(nameDeclaration);

                            // don't "remove" the field if it's a ghost to another field
                            if (variableField.GhostedField == null)
	                            variableField.WasRemoved = true;

                            // remove the vardecl from the declaration list, and if the
                            // declaration list is now empty, remove it, too
                            RemoveDeclarationItem(declaration, varDecl, ref deferredRemovals);
                        }
                    }
                    else if (varDecl.Parent is ForInStatement)
                    {
                        // then this is okay
                        throwWarning = false;
                    }
                }
                else if ((bindingIdentifier = nameDeclaration as BindingIdentifier) != null)
                {
                    // flush any pending removals before modifying binding patterns that may share a Declaration
                    FlushDeferredRemovals(deferredRemovals);

                    // try deleting the binding pattern declaration
                    DeleteFromBindingPattern(bindingIdentifier, true);
                }
            }

            if (throwWarning && variableField.HasNoReferences)
            {
                // not referenced -- throw a warning, assuming it hasn't been "removed" 
                // via an optimization or something.
                variableField.OriginalContext.HandleError(
                    JSError.VariableDefinedNotReferenced,
                    false);
            }
        }

        static void SingleReferenceVariableField(
            JSVariableField variableField,
            ref Dictionary<Declaration, HashSet<VariableDeclaration>> deferredRemovals)
        {
            // local fields that only have one declaration
            if (variableField.Declarations.Count == 1)
            {
                // there should only be one, it should be a vardecl, and 
                // either no initializer or a constant initializer
                var nameDeclaration = variableField.OnlyDeclaration;
                var varDecl = nameDeclaration.IfNotNull(d => d.Parent as VariableDeclaration);
                if (varDecl != null
                    && varDecl.Initializer != null
                    && varDecl.Initializer.IsConstant)
                {
                    // there should only be one
                    var reference = variableField.OnlyReference;
                    if (reference != null)
                    {
                        // if the reference is not being assigned to, it is not an outer reference
                        // (meaning the lookup is in the same scope as the declaration), and the
                        // lookup is after the declaration
                        if (!reference.IsAssignment
                            && reference.VariableField != null
                            && reference.VariableField.OuterField == null
                            && reference.VariableField.CanCrunch
                            && !reference.VariableField.IsExported
                            && varDecl.Index < reference.Index
                            && !IsIterativeReference(varDecl.Initializer, reference))
                        {
                            // so we have a declaration assigning a constant value, and only one
                            // reference reading that value. replace the reference with the constant
                            // and get rid of the declaration.
                            // transform: var lookup=constant;lookup   ==>   constant
                            // remove the vardecl
                            var declaration = varDecl.Parent as Declaration;
                            if (declaration != null)
                            {
                                // replace the reference with the constant
                                variableField.References.Remove(reference);
                                var refNode = reference as AstNode;

                                if (refNode.Parent is ObjectLiteralProperty olp)
                                {
                                    // This block may not be complete, does this cover all cases?
	                                olp.Value = varDecl.Initializer;
	                                if (olp.Name == null)
		                                olp.Name = new ObjectLiteralField(variableField.Name, declaration.FindPrimitiveType(), olp.Context);
                                }
                                else
	                                refNode.Parent?.ReplaceChild(refNode, varDecl.Initializer);


                                // we're also going to remove the declaration itself
                                variableField.Declarations.Remove(nameDeclaration);
                                variableField.WasRemoved = true;

                                // remove the vardecl from the declaration list
                                // and if the declaration is now empty, remove it, too
                                RemoveDeclarationItem(declaration, varDecl, ref deferredRemovals);
                            }
                        }
                    }
                }
            }
        }

        static bool IsIterativeReference(AstNode initializer, INameReference reference)
        {
            // we only care about array and regular expressions with the global switch at this point.
            // if it's not one of those types, then go ahead and assume iterative reference doesn't matter.
            var regExp = initializer as RegExpLiteral;
            if (initializer is ArrayLiteral 
                || initializer is ObjectLiteral
                || (regExp != null && regExp.PatternSwitches != null && regExp.PatternSwitches.IndexOf("g", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                // get the parent block for the initializer. We'll use this as a stopping point in our loop.
                var parentBlock = GetParentBlock(initializer);

                // walk up the parent chain from the reference. If we find a while, a for, or a do-while,
                // then we know this reference is iteratively called.
                // stop when the parent is null, the same block containing the initializer, or a function object.
                // (because a function object will step out of scope, and we know we should be in the same scope)
                var child = reference as AstNode;
                var parent = child.Parent;
                while (parent != null && parent != parentBlock && !(parent is FunctionObject))
                {
                    // while or do-while is iterative -- the condition and the body are both called repeatedly.
                    if (parent is WhileStatement || parent is DoWhileStatement)
                    {
                        return true;
                    }

                    // for-statements call the condition, the incrementer, and the body repeatedly, but not the
                    // initializer.
                    var forNode = parent as ForStatement;
                    if (forNode != null && child != forNode.Initializer)
                    {
                        return true;
                    }

                    // in forin-statements, only the body is repeated, the collection is evaluated only once.
                    var forInStatement = parent as ForInStatement;
                    if (forInStatement != null && child == forInStatement.Body)
                    {
                        return true;
                    }

                    // go up
                    child = parent;
                    parent = parent.Parent;
                }
            }

            return false;
        }

        /// <summary>
        /// Return the first Block node in the tree starting from the given node and working up through the parent nodes.
        /// </summary>
        /// <param name="node">initial node</param>
        /// <returns>first block node in the node tree</returns>
        static BlockStatement GetParentBlock(AstNode node)
        {
            while(node != null)
            {
                // see if the current node is a block, and if so, return it.
                var block = node as BlockStatement;
                if (block != null)
                {
                    return block;
                }

                // try the parent
                node = node.Parent;
            }

            // if we get here, we never found a parent block.
            return null;
        }

        protected void ManualRenameFields()
        {
            // if the local-renaming kill switch is on, we won't be renaming ANYTHING, so we'll have nothing to do.
            if (Settings.IsModificationAllowed(TreeModifications.LocalRenaming))
            {
                // if the parser settings has a list of rename pairs, we will want to go through and rename
                // any matches
                if (Settings.HasRenamePairs)
                {
                    // go through the list of fields in this scope. Anything defined in the script that
                    // is in the parser rename map should be renamed and the auto-rename flag reset so
                    // we don't change it later.
                    foreach (var varField in NameTable.Values)
                    {
                        // don't rename outer fields (only actual fields), 
                        // and we're only concerned with global or local variables --
                        // those which are defined by the script (not predefined, not the arguments object)
                        if (varField.OuterField == null 
                            && (varField.FieldType != FieldType.Arguments && varField.FieldType != FieldType.Predefined))
                        {
                            // see if the name is in the parser's rename map
                            string newName = Settings.GetNewName(varField.Name);
                            if (!string.IsNullOrEmpty(newName))
                            {
                                // it is! Change the name of the field, but make sure we reset the CanCrunch flag
                                // or setting the "crunched" name won't work.
                                // and don't bother making sure the name doesn't collide with anything else that
                                // already exists -- if it does, that's the developer's fault.
                                // TODO: should we at least throw a warning?
                                varField.CanCrunch = true;
                                varField.CrunchedName = newName;

                                // and make sure we don't crunch it later
                                varField.CanCrunch = false;
                            }
                        }
                    }
                }

                // if the parser settings has a list of no-rename names, then we will want to also mark any
                // fields that match and are still slated to rename as uncrunchable so they won't get renamed.
                // if the settings say we're not going to renaming anything automatically (KeepAll), then we 
                // have nothing to do.
                if (Settings.LocalRenaming != LocalRenaming.KeepAll)
                {
                    foreach (var noRename in Settings.NoAutoRenameCollection)
                    {
                        // don't rename outer fields (only actual fields), 
                        // and we're only concerned with fields that can still
                        // be automatically renamed. If the field is all that AND is listed in
                        // the collection, set the CanCrunch to false
                        JSVariableField varField;
                        if (NameTable.TryGetValue(noRename, out varField)
                            && varField.OuterField == null
                            && varField.CanCrunch)
                        {
                            // no, we don't want to crunch this field
                            varField.CanCrunch = false;
                        }
                    }
                }
            }
        }

        #endregion

        #region crunching methods

        internal void ValidateGeneratedNames()
        {
            // check all the variables defined within this scope.
            // we're looking for uncrunched generated fields.
            foreach (JSVariableField variableField in NameTable.Values)
            {
                if (variableField.IsGenerated
                    && variableField.CrunchedName == null)
                {
                    // we need to rename this field.
                    // first we need to walk all the child scopes depth-first
                    // looking for references to this field. Once we find a reference,
                    // we then need to add all the other variables referenced in those
                    // scopes and all above them (from here) so we know what names we
                    // can't use.
                    var avoidTable = new HashSet<string>();
                    GenerateAvoidList(avoidTable, variableField.Name);

                    // now that we have our avoid list, create a crunch enumerator from it
                    CrunchEnumerator crunchEnum = new CrunchEnumerator(avoidTable);

                    // and use it to generate a new name
                    variableField.CrunchedName = crunchEnum.NextName();
                }
            }

            // recursively traverse through our children
            foreach (ActivationObject scope in ChildScopes)
            {
                if (!scope.Existing)
                {
                    scope.ValidateGeneratedNames();
                }
            }
        }

        bool GenerateAvoidList(HashSet<string> table, string name)
        {
            // our reference flag is based on what was passed to us
            bool isReferenced = false;

            // depth first, so walk all the children
            foreach (ActivationObject childScope in ChildScopes)
            {
                // if any child returns true, then it or one of its descendents
                // reference this variable. So we reference it, too
                if (childScope.GenerateAvoidList(table, name))
                {
                    // we'll return true because we reference it
                    isReferenced = true;
                }
            }

            if (!isReferenced)
            {
                // none of our children reference the scope, so see if we do
                isReferenced = NameTable.ContainsKey(name);
            }

            if (isReferenced)
            {
                // if we reference the name or are in line to reference the name,
                // we need to add all the variables we reference to the list
                foreach (var variableField in NameTable.Values)
                {
                    table.Add(variableField.ToString());
                }
            }

            // return whether or not we are in the reference chain
            return isReferenced;
        }

        internal virtual void AutoRenameFields()
        {
            // if we're not known at compile time, then we can't crunch
            // the local variables in this scope, because we can't know if
            // something will reference any of it at runtime.
            // eval is something that will make the scope unknown because we
            // don't know what eval will evaluate to until runtime
            if (m_isKnownAtCompileTime)
            {
                // get an array of all the uncrunched local variables defined in this scope
                var localFields = GetUncrunchedLocals();
                if (localFields != null)
                {
                    // create a crunch-name enumerator, taking into account any fields within our
                    // scope that have already been crunched.
                    var avoidSet = new HashSet<string>();
                    foreach (var field in NameTable.Values)
                    {
                        // if the field can't be crunched, or if it can but we've already crunched it,
                        // or if it's an outer variable (that hasn't been generated) and its OWNING scope isn't known 
                        // (and therefore we CANNOT crunch it),
                        // then add it to the avoid list so we don't reuse that name
                        if (!field.CanCrunch || field.CrunchedName != null
                            || (field.OuterField != null && !field.IsGenerated && field.OwningScope != null && !field.OwningScope.IsKnownAtCompileTime))
                        {
                            avoidSet.Add(field.ToString());
                        }
                    }

                    // Block-scoped lexical declarations cannot reuse the output names of var
                    // declarations that appear within the same block. Those var declarations
                    // live in the enclosing variable scope, so they won't be in this NameTable.
                    if (this is BlockScope)
                    {
                        foreach (var varDecl in VarDeclaredNames)
                        {
                            avoidSet.Add(varDecl.VariableField.IfNotNull(f => f.ToString()) ?? varDecl.Name);
                        }
                    }

                    HashSet<ActivationObject> addedLexicalScopes = null;
                    foreach (var localField in localFields)
                    {
                        AddLexicalNamesFromContainingScopes(avoidSet, localField, ref addedLexicalScopes);
                    }

                    if (this is BlockScope && ContainsFunctionDeclaration(LexicallyDeclaredNames))
                    {
                        AddAncestorScopeNames(avoidSet, this);
                    }

                    var crunchEnum = new CrunchEnumerator(avoidSet);
                    foreach (var localField in localFields)
                    {
                        // if we are an unambiguous reference to a named function expression and we are not
                        // referenced by anyone else, then we can just skip this variable because the
                        // name will be stripped from the output anyway.
                        // we also always want to crunch "placeholder" fields.
                        if (localField.CanCrunch
                            && (localField.RefCount > 0 || localField.IsDeclared || localField.IsPlaceholder
                            || !(Settings.RemoveFunctionExpressionNames && Settings.IsModificationAllowed(TreeModifications.RemoveFunctionExpressionNames))))
                        {
                            localField.CrunchedName = crunchEnum.NextName();
                        }
                    }
                }
            }

            // then traverse through our children
            foreach (ActivationObject scope in ChildScopes)
            {
                scope.AutoRenameFields();
            }
        }

        static void AddLexicalNamesFromContainingScopes(
            HashSet<string> avoidSet,
            JSVariableField localField,
            ref HashSet<ActivationObject> addedLexicalScopes)
        {
            if (avoidSet == null || localField == null)
            {
                return;
            }

            foreach (var declaration in localField.Declarations)
            {
                for (var ancestor = declaration as AstNode; ancestor != null; ancestor = ancestor.Parent)
                {
                    var scope = GetContainingLexicalScope(ancestor);
                    if (scope != null
                        && (addedLexicalScopes == null || !addedLexicalScopes.Contains(scope))
                        && scope.VarDeclaredName(localField.Name) != null)
                    {
                        if (addedLexicalScopes == null)
                        {
                            addedLexicalScopes = new HashSet<ActivationObject>();
                        }

                        addedLexicalScopes.Add(scope);
                        foreach (var lexDecl in scope.LexicallyDeclaredNames)
                        {
                            avoidSet.Add(lexDecl.VariableField.IfNotNull(f => f.ToString()) ?? lexDecl.Name);
                        }
                    }
                }
            }
        }

        static ActivationObject GetContainingLexicalScope(AstNode ancestor)
        {
            if (ancestor is BlockStatement block
                && block.EnclosingScope != null
                && block.EnclosingScope.ScopeType == ScopeType.Lexical)
            {
                return block.EnclosingScope;
            }

            if (ancestor is SwitchStatement switchStatement)
            {
                return switchStatement.BlockScope;
            }

            if (ancestor is ForStatement forStatement)
            {
                return forStatement.BlockScope;
            }

            if (ancestor is ForInStatement forInStatement)
            {
                return forInStatement.BlockScope;
            }

            if (ancestor is ComprehensionNode comprehension)
            {
                return comprehension.BlockScope;
            }

            return null;
        }

        static bool ContainsFunctionDeclaration(IEnumerable<INameDeclaration> declarations)
        {
            foreach (var declaration in declarations)
            {
                if (declaration?.Parent is FunctionObject)
                {
                    return true;
                }
            }

            return false;
        }

        static void AddAncestorScopeNames(HashSet<string> avoidSet, ActivationObject scope)
        {
            for (var current = scope?.Parent; current != null; current = current.Parent)
            {
                foreach (var field in current.NameTable.Values)
                {
                    if (field != null)
                    {
                        avoidSet.Add(field.ToString());
                    }
                }
            }
        }

        internal IEnumerable<JSVariableField> GetUncrunchedLocals()
        {
            // there can't be more uncrunched fields than total fields
            var list = new List<JSVariableField>(NameTable.Count);
            foreach (var variableField in NameTable.Values)
            {
                // if the field is defined in this scope and hasn't been crunched
                // AND can still be crunched AND wasn't removed during the optimization process
                if (variableField != null && variableField.OuterField == null && variableField.CrunchedName == null
                    && variableField.CanCrunch && !variableField.WasRemoved)
                {
                    // if local renaming is not crunch all, then it must be crunch all but localization
                    // (we don't get called if we aren't crunching anything). 
                    // SO for the first clause:
                    // IF we are crunch all, we're good; but if we aren't crunch all, then we're only good if
                    //    the name doesn't start with "L_".
                    // The second clause is only computed IF we already think we're good to go.
                    // IF we aren't preserving function names, then we're good. BUT if we are, we're
                    // only good to go if this field doesn't represent a function object.
                    if ((Settings.LocalRenaming == LocalRenaming.CrunchAll
                        || !variableField.Name.StartsWith("L_", StringComparison.Ordinal))
                        && !(Settings.PreserveFunctionNames && variableField.IsFunction))
                    {
                        list.Add(variableField);
                    }
                }
            }

            if (list.Count == 0)
            {
                return null;
            }

            // sort the array and return it
            list.Sort(ReferenceComparer.Instance);
            return list;
        }

        #endregion

        #region field-management methods

        public virtual JSVariableField this[string name]
        {
            get
            {
                JSVariableField variableField;
                // check to see if this name is already defined in this scope
                if (!NameTable.TryGetValue(name, out variableField))
                {
                    // not in this scope
                    variableField = null;
                }
                return variableField;
            }
        }

        /// <summary>
        /// See if the given name will resolve to a field; do not create any inner fields
        /// or unknown global fields along the way.
        /// </summary>
        /// <param name="name">name to resolve</param>
        /// <returns>an existing resolved field, or null if nothing exists</returns>
        public JSVariableField CanReference(string name)
        {
            // check for this scope.
            var variableField = this[name];

            // if we didn't find anything, go up the chain until we find something.
            if (variableField == null)
            {
                var parentScope = this.Parent;
                while (parentScope != null && variableField == null)
                {
                    variableField = parentScope[name];
                    parentScope = parentScope.Parent;
                }
            }

            return variableField;
        }

        /// <summary>
        /// Resolve the name in this scope, or go up the chain adding inner fields
        /// along the way until the final reference is found, creating an unknown global
        /// field if necessary.
        /// </summary>
        /// <param name="name">name to resolve</param>
        /// <returns>resolved variable field (should never be null)</returns>
        public JSVariableField FindReference(string name)
        {
            // see if we have it
            var variableField = this[name];

            // if we didn't find anything and this scope has a parent
            if (variableField == null && name != null)
            {
                // if this is the super reference and we have one....
                if (string.CompareOrdinal(name, "super") == 0 && this.HasSuperBinding)
                {
                    variableField = new JSVariableField(FieldType.Super, name, 0, null);
                    NameTable.Add(name, variableField);
                }
                else if (this.Parent != null)
                {
                    // recursively go up the scope chain to find a reference,
                    // then create an inner field to point to it and we'll return
                    // that one.
                    variableField = CreateInnerField(this.Parent.FindReference(name));

                    // mark it as a placeholder. we might be going down a chain of scopes,
                    // where we will want to reserve the variable name, but not actually reference it.
                    // at the end where it is actually referenced we will reset the flag.
                    variableField.IsPlaceholder = true;
                }
                else
                {
                    // must be global scope. the field is undefined!
                    variableField = AddField(new JSVariableField(FieldType.UndefinedGlobal, name, 0, null));
                }
            }

            return variableField;
        }

        public virtual JSVariableField DeclareField(string name, object value, FieldAttributes attributes)
        {
            JSVariableField variableField;
            if (!NameTable.TryGetValue(name, out variableField))
            {
                variableField = CreateField(name, value, attributes);
                AddField(variableField);
            }
            return variableField;
        }

        public virtual JSVariableField CreateField(JSVariableField outerField)
        {
            // use the same type as the outer field by default
            return outerField.IfNotNull(o => new JSVariableField(o.FieldType, o));
        }

        public abstract JSVariableField CreateField(string name, object value, FieldAttributes attributes);

        public virtual JSVariableField CreateInnerField(JSVariableField outerField)
        {
            JSVariableField innerField = null;
            if (outerField != null)
            {
                // create a new inner field to be added to our scope
                innerField = CreateField(outerField);
                AddField(innerField);
            }

            return innerField;
        }

        internal JSVariableField AddField(JSVariableField variableField)
        {
            // add it to our name table 
            NameTable[variableField.Name] = variableField;

            // set the owning scope to this is we are the outer field, or the outer field's
            // owning scope if this is an inner field
            variableField.OwningScope = variableField.OuterField == null ? this : variableField.OuterField.OwningScope;
            return variableField;
        }

        public INameDeclaration VarDeclaredName(string name)
        {
            return m_varDeclaredNames.FindByName(name);
        }

        public INameDeclaration LexicallyDeclaredName(string name)
        {
            return m_lexicallyDeclaredNames.FindByName(name);
        }

        sealed class NameDeclarationSet : ICollection<INameDeclaration>
        {
            readonly HashSet<INameDeclaration> m_items = new HashSet<INameDeclaration>();
            Dictionary<string, INameDeclaration> m_byName;
            int m_version;
            int m_mapVersion = -1;

            public int Count => m_items.Count;

            public bool IsReadOnly => false;

            public void Add(INameDeclaration item)
            {
                if (m_items.Add(item))
                {
                    ++m_version;
                }
            }

            public void Clear()
            {
                if (m_items.Count > 0)
                {
                    m_items.Clear();
                    ++m_version;
                }
            }

            public bool Contains(INameDeclaration item) => m_items.Contains(item);

            public void CopyTo(INameDeclaration[] array, int arrayIndex) => m_items.CopyTo(array, arrayIndex);

            public bool Remove(INameDeclaration item)
            {
                if (m_items.Remove(item))
                {
                    ++m_version;
                    return true;
                }

                return false;
            }

            public IEnumerator<INameDeclaration> GetEnumerator() => m_items.GetEnumerator();

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => m_items.GetEnumerator();

            public INameDeclaration FindByName(string name)
            {
                if (name == null || m_items.Count == 0)
                {
                    return null;
                }

                if (m_items.Count <= 8)
                {
                    foreach (var decl in m_items)
                    {
                        if (string.CompareOrdinal(decl.Name, name) == 0)
                        {
                            return decl;
                        }
                    }

                    return null;
                }

                if (m_byName == null || m_mapVersion != m_version)
                {
                    var map = new Dictionary<string, INameDeclaration>(m_items.Count, StringComparer.Ordinal);
                    foreach (var decl in m_items)
                    {
                        if (decl.Name != null && !map.ContainsKey(decl.Name))
                        {
                            map[decl.Name] = decl;
                        }
                    }

                    m_byName = map;
                    m_mapVersion = m_version;
                }

                return m_byName.TryGetValue(name, out var found) ? found : null;
            }
        }

        public void AddGlobal(string name)
        {
            // first, go up to the global scope
            var scope = this;
            while (scope.Parent != null)
            {
                scope = scope.Parent;
            }

            // now see if there is a field with that name already; 
            // will return a non-null field object if there is.
            var field = scope[name];
            if (field == null)
            {
                // nothing with this name. Add it as a global field
                scope.AddField(scope.CreateField(name, null, 0));
            }
        }

        #endregion
    }
}
