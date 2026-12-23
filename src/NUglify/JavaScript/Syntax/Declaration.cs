// declaration.cs
//
// Copyright 2012 Microsoft Corporation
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
using NUglify.Helpers;
using NUglify.JavaScript.Visitors;

namespace NUglify.JavaScript.Syntax
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1710:IdentifiersShouldHaveCorrectSuffix", Justification = "AST statement")]
    public abstract class Declaration : Statement, IEnumerable<VariableDeclaration>
    {
        const int DuplicateIndexThreshold = 16;

        struct SimpleBindingEntry
        {
            public int InitializedCount;
            public VariableDeclaration UninitializedDecl;
            public List<VariableDeclaration> ExtraUninitializedDecls;
        }

	    List<VariableDeclaration> m_list;
        Dictionary<string, SimpleBindingEntry> m_simpleBindingIndex;

        public JSToken StatementToken { get; set; }

        public SourceContext KeywordContext { get; set; }

        public int Count
        {
            get { return m_list.Count; }
        }

        public VariableDeclaration this[int index]
        {
            get { return m_list[index]; }
            set
            {
                IndexRemove(m_list[index]);
                UnlinkParent(m_list[index]);
                if (value != null)
                {
                    m_list[index] = value;
                    m_list[index].Parent = this;
                    IndexAdd(value);
                }
                else
                {
                    m_list.RemoveAt(index);
                }
            }
        }

        public ActivationObject Scope { get; set; }

        public override bool IsDeclaration
        {
            get
            {
                // always considered a declaration
                return true;
            }
        }

        protected Declaration(SourceContext context)
            : base(context)
        {
            m_list = new List<VariableDeclaration>();
        }

        public override IEnumerable<AstNode> Children
        {
            get
            {
                return FastEnumerateNonNullNodes(m_list);
            }
        }

        public override bool ReplaceChild(AstNode oldNode, AstNode newNode)
        {
            for (int ndx = 0; ndx < m_list.Count; ++ndx)
            {
                if (m_list[ndx] == oldNode)
                {
                    if (newNode == null)
                    {
                        // found the item, but we just want to remove it after we unhook it
                        IndexRemove(m_list[ndx]);
                        m_list[ndx].IfNotNull(n => n.Parent = (n.Parent == this) ? null : n.Parent);
                        m_list.RemoveAt(ndx);
                    }
                    else
                    {
                        // if the new node isn't a variabledeclaration, ignore the call
                        VariableDeclaration newDecl = newNode as VariableDeclaration;
                        if (newNode == null || newDecl != null)
                        {
                            IndexRemove(m_list[ndx]);
                            m_list[ndx].IfNotNull(n => n.Parent = (n.Parent == this) ? null : n.Parent);
                            m_list[ndx] = newDecl;
                            newDecl.Parent = this;
                            IndexAdd(newDecl);
                            return true;
                        }
                    }

                    break;
                }
            }

            return false;
        }

        public void Append(AstNode element)
        {
            var decl = element as VariableDeclaration;
            if (decl != null)
            {
                // first check the list for existing instances of this name.
                // if there are no duplicates (indicated by returning true), add it to the list.
                // if there is a dup (indicated by returning false) then that dup
                // has an initializer, and we DON'T want to add this new one if it doesn't
                // have it's own initializer.
                if (HandleDuplicates(decl.Binding) || decl.Initializer != null)
                {
                    // set the parent and add it to the list
                    decl.Parent = this;
                    m_list.Add(decl);
                    IndexAdd(decl);
                    UpdateWith(decl.Context);
                }
            }
            else
            {
                // TODO: what should we do if we try to add a const to a var, or a var to a const???
                var otherVar = element as Declaration;
                if (otherVar != null)
                {
                    for (int ndx = 0; ndx < otherVar.m_list.Count; ++ndx)
                    {
                        Append(otherVar.m_list[ndx]);
                    }
                }
            }
        }

        public void InsertAt(int index, AstNode element)
        {
            VariableDeclaration decl = element as VariableDeclaration;
            if (decl != null)
            {
                // first check the list for existing instances of this name.
                // if there are no duplicates (indicated by returning true), add it to the list.
                // if there is a dup (indicated by returning false) then that dup
                // has an initializer, and we DON'T want to add this new one if it doesn't
                // have it's own initializer.
                if (HandleDuplicates(decl.Binding) || decl.Initializer != null)
                {
                    // set the parent and add it to the list
                    decl.Parent = this;
                    m_list.Insert(index, decl);
                    IndexAdd(decl);
                }
            }
            else
            {
                // TODO: what should we do if we try to add a const to a var, or a var to a const???
                var otherVar = element as Declaration;
                if (otherVar != null)
                {
                    if (otherVar.m_list.Count == 1)
                    {
                        InsertAt(index, otherVar.m_list[0]);
                    }
                    else if (otherVar.m_list.Count > 1)
                    {
                        // Walk backwards to preserve exact HandleDuplicates semantics, but batch the list
                        // insertion into a single InsertRange call to avoid O(N^2) list shifting.
                        var reversed = new List<VariableDeclaration>(otherVar.m_list.Count);
                        Dictionary<string, int> batchIndex = null;
                        for (int ndx = otherVar.m_list.Count - 1; ndx >= 0; --ndx)
                        {
                            var otherDecl = otherVar.m_list[ndx];
                            var notDuplicate = HandleDuplicates(otherDecl.Binding);

                            var testName = (otherDecl.Binding as BindingIdentifier).IfNotNull(b => b.Name);
                            if (!testName.IsNullOrWhiteSpace() && batchIndex != null && batchIndex.TryGetValue(testName, out var existingPos))
                            {
                                if (existingPos < 0)
                                {
                                    notDuplicate = false;
                                }
                                else
                                {
                                    reversed[existingPos].Parent = null;
                                    reversed[existingPos] = null;
                                    batchIndex.Remove(testName);
                                }
                            }

                            if (notDuplicate || otherDecl.Initializer != null)
                            {
                                otherDecl.Parent = this;
                                var pos = reversed.Count;
                                reversed.Add(otherDecl);

                                if (!testName.IsNullOrWhiteSpace())
                                {
                                    if (batchIndex == null)
                                    {
                                        batchIndex = new Dictionary<string, int>(otherVar.m_list.Count, StringComparer.Ordinal);
                                    }

                                    if (otherDecl.Initializer != null)
                                    {
                                        batchIndex[testName] = -1;
                                    }
                                    else if (!batchIndex.ContainsKey(testName))
                                    {
                                        batchIndex[testName] = pos;
                                    }
                                }
                            }
                        }

                        if (reversed.Count > 0)
                        {
                            var forward = new List<VariableDeclaration>(reversed.Count);
                            for (var ndx = reversed.Count - 1; ndx >= 0; --ndx)
                            {
                                if (reversed[ndx] != null)
                                {
                                    forward.Add(reversed[ndx]);
                                }
                            }

                            if (index > m_list.Count)
                            {
                                index = m_list.Count;
                            }

                            m_list.InsertRange(index, forward);
                            if (m_simpleBindingIndex != null)
                            {
                                for (var ndx = 0; ndx < forward.Count; ++ndx)
                                {
                                    IndexAdd(forward[ndx]);
                                }
                            }
                        }
                    }
                }
            }
        }

        internal void InvalidateDuplicateIndex()
        {
            m_simpleBindingIndex = null;
        }

        void EnsureDuplicateIndex()
        {
            if (m_simpleBindingIndex != null)
            {
                return;
            }

            m_simpleBindingIndex = new Dictionary<string, SimpleBindingEntry>(m_list.Count, StringComparer.Ordinal);
            for (var ndx = 0; ndx < m_list.Count; ++ndx)
            {
                IndexAdd(m_list[ndx]);
            }
        }

        void IndexAdd(VariableDeclaration decl)
        {
            if (m_simpleBindingIndex == null || decl == null)
            {
                return;
            }

            var name = (decl.Binding as BindingIdentifier).IfNotNull(b => b.Name);
            if (name.IsNullOrWhiteSpace())
            {
                return;
            }

            m_simpleBindingIndex.TryGetValue(name, out var entry);
            if (decl.Initializer != null)
            {
                entry.InitializedCount++;
            }
            else if (entry.UninitializedDecl == null)
            {
                entry.UninitializedDecl = decl;
            }
            else
            {
                if (entry.ExtraUninitializedDecls == null)
                {
                    entry.ExtraUninitializedDecls = new List<VariableDeclaration>();
                }

                entry.ExtraUninitializedDecls.Add(decl);
            }

            m_simpleBindingIndex[name] = entry;
        }

        void IndexRemove(VariableDeclaration decl)
        {
            if (m_simpleBindingIndex == null || decl == null)
            {
                return;
            }

            var name = (decl.Binding as BindingIdentifier).IfNotNull(b => b.Name);
            if (name.IsNullOrWhiteSpace() || !m_simpleBindingIndex.TryGetValue(name, out var entry))
            {
                return;
            }

            if (decl.Initializer != null)
            {
                if (entry.InitializedCount > 0)
                {
                    entry.InitializedCount--;
                }
            }
            else if (entry.UninitializedDecl == decl)
            {
                if (entry.ExtraUninitializedDecls != null && entry.ExtraUninitializedDecls.Count > 0)
                {
                    var last = entry.ExtraUninitializedDecls.Count - 1;
                    entry.UninitializedDecl = entry.ExtraUninitializedDecls[last];
                    entry.ExtraUninitializedDecls.RemoveAt(last);
                }
                else
                {
                    entry.UninitializedDecl = null;
                }
            }
            else if (entry.ExtraUninitializedDecls != null)
            {
                entry.ExtraUninitializedDecls.Remove(decl);
            }

            if (entry.InitializedCount == 0
                && entry.UninitializedDecl == null
                && (entry.ExtraUninitializedDecls == null || entry.ExtraUninitializedDecls.Count == 0))
            {
                m_simpleBindingIndex.Remove(name);
            }
            else
            {
                m_simpleBindingIndex[name] = entry;
            }
        }

        bool HandleDuplicates(AstNode binding)
        {
            var notDuplicate = true;

            // TODO: for now, just do this logic for simple binding identifiers.
            // would be nice to also remove duplicates if they are in binding patterns (object literal and array literals)
            var testName = (binding as BindingIdentifier).IfNotNull(b => b.Name);
            if (!testName.IsNullOrWhiteSpace())
            {
                if (m_simpleBindingIndex == null && m_list.Count < DuplicateIndexThreshold)
                {
                    // walk backwards because we'll be removing items from the list
                    for (var ndx = m_list.Count - 1; ndx >= 0; --ndx)
                    {
                        var varDecl = m_list[ndx];

                        // if the binding is a simple identifier and the names match
                        var bindingIdentifier = varDecl.Binding as BindingIdentifier;
                        if (bindingIdentifier != null && string.CompareOrdinal(bindingIdentifier.Name, testName) == 0)
                        {
                            // check the initializer. If there is no initializer, then
                            // we want to remove it because we'll be adding a new one.
                            // but if there is an initializer, keep it but return false
                            // to indicate that there is still a duplicate in the list, 
                            // and that dup has an initializer.
                            if (varDecl.Initializer == null)
                            {
                                varDecl.Parent = null;
                                m_list.RemoveAt(ndx);
                            }
                            else
                            {
                                notDuplicate = false;
                            }
                        }
                    }
                }
                else
                {
                    EnsureDuplicateIndex();
                    if (m_simpleBindingIndex.TryGetValue(testName, out var entry))
                    {
                        if (entry.InitializedCount > 0)
                        {
                            notDuplicate = false;
                        }

                        if (entry.UninitializedDecl != null)
                        {
                            entry.UninitializedDecl.Parent = null;
                            m_list.Remove(entry.UninitializedDecl);
                            entry.UninitializedDecl = null;
                        }

                        if (entry.ExtraUninitializedDecls != null)
                        {
                            for (var ndx = entry.ExtraUninitializedDecls.Count - 1; ndx >= 0; --ndx)
                            {
                                var extraDecl = entry.ExtraUninitializedDecls[ndx];
                                extraDecl.Parent = null;
                                m_list.Remove(extraDecl);
                            }

                            entry.ExtraUninitializedDecls = null;
                        }

                        if (entry.InitializedCount == 0)
                        {
                            m_simpleBindingIndex.Remove(testName);
                        }
                        else
                        {
                            m_simpleBindingIndex[testName] = entry;
                        }
                    }
                }
            }

            return notDuplicate;
        }

        public void RemoveAt(int index)
        {
            if (0 <= index & index < m_list.Count)
            {
                IndexRemove(m_list[index]);
                UnlinkParent(m_list[index]);
                m_list.RemoveAt(index);
            }
        }

        public void Remove(VariableDeclaration variableDeclaration)
        {
            // remove the vardecl from the list. If it was there and was
            // successfully remove, Remove will return true. At that point, if the
            // vardecl still thinks we are the parent, reset the parent pointer.
            if (variableDeclaration != null && m_list.Remove(variableDeclaration))
            {
                IndexRemove(variableDeclaration);
                if (variableDeclaration.Parent == this)
                {
                    variableDeclaration.Parent = null;
                }
            }
        }

        internal void UnlinkChildAt(int index)
        {
            var decl = m_list[index];
            if (decl != null)
            {
                UnlinkParent(decl);
                m_list[index] = null;
            }
        }

        internal void MoveChild(int fromIndex, int toIndex)
        {
            if (fromIndex != toIndex)
            {
                m_list[toIndex] = m_list[fromIndex];
                m_list[fromIndex] = null;
            }
        }

        internal void Truncate(int newCount)
        {
            if (newCount < m_list.Count)
            {
                for (var ndx = newCount; ndx < m_list.Count; ++ndx)
                {
                    UnlinkParent(m_list[ndx]);
                }

                m_list.RemoveRange(newCount, m_list.Count - newCount);
                m_simpleBindingIndex = null;
            }
        }

        internal void RemoveWhere(HashSet<VariableDeclaration> toRemove)
        {
            if (toRemove == null || toRemove.Count == 0)
            {
                return;
            }

            var writeIndex = 0;
            for (var readIndex = 0; readIndex < m_list.Count; ++readIndex)
            {
                var decl = m_list[readIndex];
                if (toRemove.Contains(decl))
                {
                    UnlinkParent(decl);
                }
                else
                {
                    if (writeIndex != readIndex)
                    {
                        m_list[writeIndex] = decl;
                    }

                    ++writeIndex;
                }
            }

            if (writeIndex < m_list.Count)
            {
                m_list.RemoveRange(writeIndex, m_list.Count - writeIndex);
                m_simpleBindingIndex = null;
            }
        }

        public bool Contains(string name)
        {
            if (!name.IsNullOrWhiteSpace())
            {
                if (m_simpleBindingIndex != null && m_simpleBindingIndex.ContainsKey(name))
                {
                    return true;
                }

                // look at each vardecl in our list
                foreach (var varDecl in m_list)
                {
                    if (varDecl.Binding is BindingIdentifier bindingIdentifier)
                    {
                        if (m_simpleBindingIndex == null && string.CompareOrdinal(name, bindingIdentifier.Name) == 0)
                        {
                            return true;
                        }
                    }
                    else
                    {
                        foreach (var nameDeclaration in BindingsVisitor.Bindings(varDecl))
                        {
                            // if it matches the target name exactly...
                            if (string.CompareOrdinal(name, nameDeclaration.Name) == 0)
                            {
                                // ...we found a match
                                return true;
                            }
                        }
                    }
                }
            }

            // if we get here, we didn't find any matches
            return false;
        }

        /// <summary>
        /// Returns true if any of the variable declarations contain initializers using the in-operator
        /// </summary>
        public override bool ContainsInOperator
        {
            get
            {
                // go through each child var-decl
                foreach (var decl in m_list)
                {
                    // if it has an initializer and it contains an in-operator, then we know that
                    // at least one of our decls contain an in-operator, so WE do.
                    if (decl.Initializer != null && decl.Initializer.ContainsInOperator)
                    {
                        return true;
                    }
                }

                // if we get here, we don't have any in-operators
                return false;
            }
        }

        #region IEnumerable<VariableDeclaration> Members

        public IEnumerator<VariableDeclaration> GetEnumerator()
        {
            return m_list.GetEnumerator();
        }

        #endregion

        #region IEnumerable Members

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return m_list.GetEnumerator();
        }

        #endregion
    }
}
