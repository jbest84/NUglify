// CssScanner.cs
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
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUglify.Helpers;

namespace NUglify.Css
{
    /// <summary>
    /// Scanner takes input stream and breaks it into Tokens
    /// </summary>
    class CssScanner
    {
        #region Constant strings

        // these strings are NOT to be localized -- they are CSS language features!
        const string c_scanIncludes = "~=";
        const string c_dashMatch = "|=";
        const string c_prefixMatch = "^=";
        const string c_suffixMatch = "$=";
        const string c_substringMatch = "*=";
        const string c_commentStart = "<!--";
        const string c_commentEnd = "-->";

        #endregion

        TextReader m_reader;
        string m_readAhead;

        // one string builder that can be used in scan methods
        StringBuilder m_scanBuilder = new StringBuilder(512);

        // one string builder that can be used for scanning string and number literals, and identifiers
        StringBuilder m_literalBuilder = new StringBuilder(128);

        char m_currentChar;

        string m_rawNumber;
        public string RawNumber { get { return m_rawNumber; } }

        CssContext m_context;

        static Regex s_leadingZeros = new Regex("^0*([0-9]+?)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        static Regex s_trailingZeros = new Regex("^([0-9]+?)0*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public bool AllowEmbeddedAspNetBlocks { get; set; }

        public bool IgnoreRazorEscapeSequence { get; set; }

        public bool GotEndOfLine { get; set; }

        public bool DecodeEscapes { get; set; }

        bool addNewLine;

        bool m_isAtEOF;// = false;
        public bool EndOfFile
        {
            get { return m_isAtEOF; }
        }

        public CssScanner(TextReader reader)
        {
            m_context = new CssContext();

            m_reader = reader;
            //m_readAhead = null;

            // get the first character
            NextChar();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity", Justification="Big case statement")]
        public CssToken NextToken(bool reduceZeros)
        {
            GotEndOfLine = false;

            // advance the context
            m_context.Advance();
            m_rawNumber = null;

            CssToken token = null;
            bool tryAgain;
            do
            {
                tryAgain = false;
                switch (m_currentChar)
                {
                    case '\0':
                        // end of file
                        m_isAtEOF = true;
                        break;

                    case '\r':
                    case '\n':
                    case '\f':
                        // we hit an end-of-line character, but treat it like any other whitespace
                        GotEndOfLine = true;
                        goto case ' ';

                    case ' ':
                    case '\t':
                        token = ScanWhiteSpace();
                        break;

                    case '/':
                        token = ScanComment();
                        if (token == null)
                        {
                            // this could happen if we processed an ajaxmin directive.
                            // go around again and try for the next token
                            tryAgain = true;
                        }
                        break;

                    case '<':
                        if (AllowEmbeddedAspNetBlocks && PeekChar() == '%')
                        {
                            token = ScanAspNetBlock();
                        }
                        else
                        {
                            token = ScanCDO();
                        }
                        break;

                    case '-':
                        token = ScanCDC();
                        if (token == null)
                        {
                            // identifier in CSS2.1 and CSS3 can start with a hyphen
                            // to indicate vendor-specific identifiers.
                            string ident = GetIdent();
                            if (ident != null)
                            {
                                // vendor-specific identifier
                                // but first see if it's a vendor-specific function!
                                if (m_currentChar == '(')
                                {
                                    // it is -- consume the parenthesis; it's part of the token
                                    NextChar();
                                    token = new CssToken(GetVendorSpecificFunctionType(ident), "-" + ident + '(', m_context);
                                }
                                else
                                {
                                    // nope -- just a regular identifier
                                    token = new CssToken(TokenType.Identifier, "-" + ident, m_context);
                                }
                            }
                            else
                            {
                                // just a hyphen character
                                token = new CssToken(TokenType.Character, '-', m_context);
                            }
                        }
                        break;

                    case '~':
                        token = ScanIncludes();
                        break;

                    case '|':
                        token = ScanDashMatch();
                        break;

                    case '^':
                        token = ScanPrefixMatch();
                        break;

                    case '$':
                        token = ScanSuffixMatch();
                        break;

                    case '*':
                        token = ScanSubstringMatch();
                        break;

                    case '\'':
                    case '"':
                        token = ScanString();
                        break;

                    case '#':
                        token = ScanHash();
                        break;

                    case '&':
                        // CSS Nesting selector. Consume exactly one '&' and emit a single
                        // NestingSelector token using the current context. String and comment
                        // contexts are consumed by ScanString/ScanComment before reaching here,
                        // so an '&' inside a literal is never tokenized as a nesting selector.
                        NextChar();
                        token = new CssToken(TokenType.NestingSelector, "&", m_context);
                        break;

                    case '@':
                        token = ScanAtKeyword();
                        break;

                    case '!':
                        token = ScanImportant();
                        break;

                    case 'U':
                    case 'u':
                        token = ScanUrl();
                        break;

                    case '0':
                    case '1':
                    case '2':
                    case '3':
                    case '4':
                    case '5':
                    case '6':
                    case '7':
                    case '8':
                    case '9':
                    case '.':
                        token = ScanNum(reduceZeros);
                        break;

                    default:
                        token = ScanIdent();
                        break;
                }
            } while (tryAgain);

            return token;
        }

        public CssToken ScanReplacementToken()
        {
            // we'll return NULL if we don't find a token
            CssToken token = null;
            var replacementToken = GetReplacementToken(false);
            if (!replacementToken.IsNullOrWhiteSpace())
            {
                token = new CssToken(TokenType.ReplacementToken, replacementToken, m_context);
            }

            return token;
        }

        static TokenType GetVendorSpecificFunctionType(string name)
        {
            // the true first hyphen was stripped off, so the first hyphen in the
            // string passed to us will be the hyphen between the vendor prefix and the
            // function name. -VENDOR-FUNCTION
            // if there is no hyphen, then treat as a weird function name.
            var indexHyphen = name.IndexOf('-');
            if (indexHyphen > 0)
            {
                switch (name.Substring(indexHyphen + 1).ToUpperInvariant())
                {
                    case "NOT":
                        return TokenType.Not;

                    case "ANY":
                        return TokenType.Any;

                    case "MATCHES":
                        return TokenType.Matches;
                }
            }

            // generic function type
            return TokenType.Function;
        }

        #region Scan... methods

        CssToken ScanWhiteSpace()
        {
            m_scanBuilder.Length = 0;
            while (IsSpace(m_currentChar))
            {
                if (m_currentChar == '\r' || m_currentChar == '\n' || m_currentChar == '\f')
                {
                    GotEndOfLine = true;
                }

                m_scanBuilder.Append(m_currentChar);
                NextChar();
            }

            return new CssToken(TokenType.Space, m_scanBuilder.ToString(), m_context);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity")]
        CssToken ScanComment()
        {
            CssToken token = null;
            NextChar();

            // build up the comment text in a string builder so we can look at it
            // afterwards, because we might not outut it if it's a special comment.
            m_scanBuilder.Length = 0;
            if (m_currentChar == '*')
            {
                NextChar();

                // everything is a comment until we get to */
                m_scanBuilder.Append("/*");

                bool terminated = false;
                while (m_currentChar != '\0')
                {
                    m_scanBuilder.Append(m_currentChar);
                    if (m_currentChar == '*' && PeekChar() == '/')
                    {
                        m_scanBuilder.Append('/');
                        NextChar(); // now points to /
                        NextChar(); // now points to following character

                        // check for comment-hack 2 -- NS4 sees /*/*//*/ as a single comment
                        // while everyone else properly parses that as two comments, which hides everything
                        // after this construct until the next comment. So this hack shows the stuff
                        // between ONLY to NS4. But we still want to crunch it, so if we just found
                        // a comment like /*/*/, check to see if the next characters are /*/. If so,
                        // treat it like the single comment NS4 sees.
                        // (and don't forget that if we want to keep them, we've turned them both into important comments)
                        if (m_scanBuilder.ToString() == "/*!/*/" && ReadString("/*/"))
                        {
                            // read string will leave the current character after the /*/ string,
                            // so add the part we just read to the string builder and we'll break
                            // out of the loop
                            m_scanBuilder.Append("/*/");
                        }
                        terminated = true;
                        break;
                    }
                    NextChar();
                }

                if (!terminated)
                {
                    ReportError(0, CssErrorCode.UnterminatedComment);
                }
            }
            else if (m_currentChar == '/' && PeekChar() != '*')
            {
                // we found '//' -- it's a JS-style single-line comment which isn't strictly
                // supported by CSS, but we're going to treat as a valid comment because 
                // developers like using them. We're not going to persist them, though, since 
                // they're not valid CSS.
                NextChar();
                m_scanBuilder.Append("//");

                // we'll find the comment up to, but not including, the next line terminator
                while (m_currentChar != '\n' && m_currentChar != '\r' && m_currentChar != '\0')
                {
                    m_scanBuilder.Append(m_currentChar);
                    NextChar();
                }
            }
            else
            {
                // A slash before a CSS block-comment opener is a delimiter,
                // not the beginning of the optional // comment extension.
                return new CssToken(TokenType.Character, '/', m_context);
            }

            // done finding the whole comment.
            // now let's look at the comment we built and see if it's a preprocessing directive
            var comment = m_scanBuilder.ToString();

            // we know the first two characters are either // or /*.
            // see if this is a special pre-processing comment format of /*/# or ///#
            // signifying a preprocessing directive
            if (string.CompareOrdinal(comment, 2, "/#", 0, 2) == 0)
            {
                // special-case /*/# or ///# comment!
                // and don't preserve any we may discover.
                if (PreprocessingDirective(comment))
                {
                    return null;
                }
            }
            
            if (comment[1] == '*')
            {
                // if this is a multi-line comment (/* ... */)
                // we want to return it as a token so the parser can decide to output it or not
                token = new CssToken(TokenType.Comment, comment, m_context);

                // see if this is a SASS-style source-directive comment
                if (TryParseSassSourceDirective(comment, out var line, out var path))
                {
                    // if the next character is a line-break, then we want to subtract one
                    // from the new context line so that we end up on the right position
                    // after consuming that line-break next.
                    if (m_currentChar == '\r' || m_currentChar == '\n' || m_currentChar == '\f')
                    {
                        --line;
                    }

                    this.OnContextChange(
                        path,
                        line,
                        1);
                }
            }
            else
            {
                // we don't want to preserve single-line (// ...)
                // so eat its terminating line break, too
                EatOneLineBreak();
            }

            return token;
        }

        /// <summary>
        /// If the current character is a linebreak, eat it without advancing
        /// our position.
        /// </summary>
        void EatOneLineBreak()
        {
            switch (m_currentChar)
            {
                case '\r':
                    NextChar();
                    if (m_currentChar == '\n')
                    {
                        NextChar();
                    }
                    break;

                case '\n':
                case '\f':
                    NextChar();
                    break;
            }
        }

        /// <summary>
        /// Scan a preprocessing directive.
        /// </summary>
        /// <param name="comment">comment text</param>
        /// <returns>true if this is one of our preprocessing directives; false otherwise</returns>
        bool PreprocessingDirective(string comment)
        {
            if (string.Compare(comment, 4, "SOURCE", 0, 6, StringComparison.OrdinalIgnoreCase) == 0)
            {
                // found our special comment: /*/#SOURCE line col path */
                if (TryParseSourceDirective(comment, out var line, out var column, out var path))
                {
                    // we got a proper line, column, and non-blank path. 
                    // if the next character is a line-break, eat it without advancing our line number
                    EatOneLineBreak();
                    
                    // reset our context with the new line and column.
                    this.OnContextChange(
                        path,
                        line,
                        column);
                }

                return true;
            }

            // not one of ours!
            return false;
        }

        /// <summary>
        /// Parses a SASS-style source-directive comment (<c>/* line &lt;line&gt;, &lt;path&gt; */</c>) in linear time.
        /// </summary>
        static bool TryParseSassSourceDirective(string comment, out int line, out string path)
        {
            line = 0;
            path = null;

            // Minimum valid form: "/* line 1, a */" (length 15)
            if (comment.Length < 15 ||
                comment[0] != '/' || comment[1] != '*' ||
                comment[comment.Length - 2] != '*' || comment[comment.Length - 1] != '/')
            {
                return false;
            }

            int index = 2;
            int end = comment.Length - 2;

            int wsStart = index;
            while (index < end && char.IsWhiteSpace(comment[index]))
            {
                index++;
            }
            if (index == wsStart)
            {
                return false;
            }

            if (end - index < 4 || string.CompareOrdinal(comment, index, "line", 0, 4) != 0)
            {
                return false;
            }
            index += 4;

            wsStart = index;
            while (index < end && char.IsWhiteSpace(comment[index]))
            {
                index++;
            }
            if (index == wsStart)
            {
                return false;
            }

            int digitsStart = index;
            while (index < end && comment[index] >= '0' && comment[index] <= '9')
            {
                index++;
            }
            if (index == digitsStart)
            {
                return false;
            }
            int digitsLength = index - digitsStart;

            if (index >= end || comment[index] != ',')
            {
                return false;
            }
            index++;

            wsStart = index;
            while (index < end && char.IsWhiteSpace(comment[index]))
            {
                index++;
            }
            if (index == wsStart)
            {
                return false;
            }

            int trailingEnd = end;
            while (trailingEnd > index && char.IsWhiteSpace(comment[trailingEnd - 1]))
            {
                trailingEnd--;
            }
            if (trailingEnd == end)
            {
                return false;
            }

            if (index >= trailingEnd || comment.IndexOf('*', index, trailingEnd - index) >= 0)
            {
                return false;
            }

            if (!int.TryParse(comment.Substring(digitsStart, digitsLength), NumberStyles.None, CultureInfo.InvariantCulture, out line))
            {
                return false;
            }

            path = comment.Substring(index, trailingEnd - index);
            return true;
        }

        /// <summary>
        /// Parses a #SOURCE preprocessing directive comment (<c>/*/#SOURCE &lt;line&gt; &lt;col&gt; &lt;path&gt; */</c>
        /// or <c>///#SOURCE &lt;line&gt; &lt;col&gt; &lt;path&gt;</c>) in linear time.
        /// </summary>
        static bool TryParseSourceDirective(string comment, out int line, out int column, out string path)
        {
            line = 0;
            column = 0;
            path = null;

            // Caller already verified prefix is "/*/#SOURCE" or "///#SOURCE" (length 10)
            if (comment.Length < 10)
            {
                return false;
            }

            bool endsWithCommentClose = comment.Length >= 12 &&
                comment[comment.Length - 2] == '*' &&
                comment[comment.Length - 1] == '/';
            int end = endsWithCommentClose ? comment.Length - 2 : comment.Length;

            int index = 10;

            int wsStart = index;
            while (index < end && char.IsWhiteSpace(comment[index]))
            {
                index++;
            }
            if (index == wsStart)
            {
                return false;
            }

            int lineStart = index;
            while (index < end && comment[index] >= '0' && comment[index] <= '9')
            {
                index++;
            }
            if (index == lineStart)
            {
                return false;
            }
            int lineLength = index - lineStart;

            wsStart = index;
            while (index < end && char.IsWhiteSpace(comment[index]))
            {
                index++;
            }
            if (index == wsStart)
            {
                return false;
            }

            int colStart = index;
            while (index < end && comment[index] >= '0' && comment[index] <= '9')
            {
                index++;
            }
            if (index == colStart)
            {
                return false;
            }
            int colLength = index - colStart;

            wsStart = index;
            while (index < end && char.IsWhiteSpace(comment[index]))
            {
                index++;
            }
            if (index == wsStart)
            {
                return false;
            }

            int pathEnd = index;
            while (pathEnd < end)
            {
                char ch = comment[pathEnd];
                if (ch == '*' || ch == '\n' || ch == '\r' || ch == '\f')
                {
                    break;
                }
                pathEnd++;
            }

            if (endsWithCommentClose)
            {
                if (pathEnd < end)
                {
                    char delim = comment[pathEnd];
                    if ((delim != '\n' && delim != '\r' && delim != '\f') ||
                        comment.IndexOf('*', pathEnd + 1, end - (pathEnd + 1)) >= 0)
                    {
                        return false;
                    }
                }
            }
            else
            {
                for (int i = pathEnd; i < end; i++)
                {
                    if (!char.IsWhiteSpace(comment[i]))
                    {
                        return false;
                    }
                }
            }

            int trimmedEnd = pathEnd;
            while (trimmedEnd > index && char.IsWhiteSpace(comment[trimmedEnd - 1]))
            {
                trimmedEnd--;
            }
            if (trimmedEnd == index)
            {
                return false;
            }

            if (!int.TryParse(comment.Substring(lineStart, lineLength), NumberStyles.None, CultureInfo.InvariantCulture, out line) ||
                !int.TryParse(comment.Substring(colStart, colLength), NumberStyles.None, CultureInfo.InvariantCulture, out column))
            {
                return false;
            }

            path = comment.Substring(index, trimmedEnd - index);
            return true;
        }

        CssToken ScanAspNetBlock()
        {
            m_scanBuilder.Length = 0;
            char prev = ' ';
            while (m_currentChar != '\0' &&
                   !(m_currentChar == '>' && prev == '%'))
            {
                m_scanBuilder.Append(m_currentChar);
                prev = m_currentChar;
                NextChar();
            }

            if (m_currentChar != '\0')
            {
                m_scanBuilder.Append(m_currentChar);

                // Read the last '>'
                NextChar();
            }

            return new CssToken(TokenType.AspNetBlock, m_scanBuilder.ToString(), m_context);
        }

        CssToken ScanCDO()
        {
            CssToken token = null;
            NextChar(); // points to !?
            if (m_currentChar == '!')
            {
                if (PeekChar() == '-')
                {
                    NextChar(); // points to -
                    if (PeekChar() == '-')
                    {
                        NextChar(); // points to second hyphen
                        NextChar();
                        token = new CssToken(TokenType.CommentOpen, c_commentStart, m_context);
                    }
                    else
                    {
                        // we want to just return the < character, but
                        // we're currently pointing to the first hyphen,
                        // so we need to add the ! to the read ahead buffer
                        PushChar('!');
                    }
                }
            }
            return (token != null ? token : token = new CssToken(TokenType.Character, '<', m_context));
        }

        CssToken ScanCDC()
        {
            CssToken token = null;
            NextChar(); // points to second hyphen?
            if (m_currentChar == '-')
            {
                if (PeekChar() == '>')
                {
                    NextChar(); // points to >
                    NextChar();
                    token = new CssToken(TokenType.CommentClose, c_commentEnd, m_context);
                }
            }
            return token;
        }

        CssToken ScanIncludes()
        {
            CssToken token = null;
            NextChar();
            if (m_currentChar == '=')
            {
                NextChar();
                token = new CssToken(TokenType.Includes, c_scanIncludes, m_context);
            }
            return (token != null ? token : new CssToken(TokenType.Character, '~', m_context));
        }

        CssToken ScanDashMatch()
        {
            CssToken token = null;
            // if the next character is an equals sign, then we have a dash-match
            if (PeekChar() == '=')
            {
                // skip the two characters
                NextChar();
                NextChar();
                token = new CssToken(TokenType.DashMatch, c_dashMatch, m_context);
            }
            else
            {
                // see if this is the start of a namespace ident
                token = ScanIdent();
            }

            // if we haven't computed a token yet, it's just a character
            if (token == null)
            {
                NextChar();
                token = new CssToken(TokenType.Character, '|', m_context);
            }
            return token;
        }

        CssToken ScanPrefixMatch()
        {
            CssToken token = null;
            NextChar();
            if (m_currentChar == '=')
            {
                NextChar();
                token = new CssToken(TokenType.PrefixMatch, c_prefixMatch, m_context);
            }
            return (token != null ? token : new CssToken(TokenType.Character, '^', m_context));
        }

        CssToken ScanSuffixMatch()
        {
            CssToken token = null;
            NextChar();
            if (m_currentChar == '=')
            {
                NextChar();
                token = new CssToken(TokenType.SuffixMatch, c_suffixMatch, m_context);
            }
            return (token != null ? token : new CssToken(TokenType.Character, '$', m_context));
        }

        CssToken ScanSubstringMatch()
        {
            CssToken token = null;
            if (PeekChar() == '=')
            {
                // skip the two characters and return a substring match
                NextChar();
                NextChar();
                token = new CssToken(TokenType.SubstringMatch, c_substringMatch, m_context);
            }
            else
            {
                // see if this asterisk is a namespace portion of an identifier
                token = ScanIdent();
            }
            if (token == null)
            {
                // skip the * and return a character token
                NextChar();
                token = new CssToken(TokenType.Character, '*', m_context);
            }
            return token;
        }

        CssToken ScanString()
        {
            // get the string literal
            string stringLiteral = GetString();

            // the literal must include both delimiters to be valid, so it has to AT LEAST
            // be two characters long. And then the first and the last characters should be
            // the same
            bool isValidString = (stringLiteral.Length >= 2
                && stringLiteral[0] == stringLiteral[stringLiteral.Length - 1]);

            return new CssToken(
              (isValidString ? TokenType.String : TokenType.Error),
              stringLiteral,
              m_context
              );
        }

        CssToken ScanHash()
        {
            // skip the hash character
            NextChar();

            // if the next character is a %, then check to see if it's a replacement token.
            // otherwise just do the normal syntax of a name
            var name = m_currentChar == '%'
                ? GetReplacementToken(true)
                : GetName();

            // if we found a name or a replacement token, then return a hash token.
            // otherwise it's just a character token.
            return name == null
                ? new CssToken(TokenType.Character, '#', m_context)
                : new CssToken(TokenType.Hash, '#' + name, m_context);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity")]
        CssToken ScanAtKeyword()
        {
            NextChar();

            // by default we're just going to return a character token for the "@" sign -- unless it
            // is followed by an identifier, in which case it's an at-symbol.
            TokenType tokenType = TokenType.Character;

            // if the "@" symbol is immediately followed by another "@" and if we have enabled the option
            // for the Razor escape sequence, then this is okay.
            var doubleAt = (m_currentChar == '@') && IgnoreRazorEscapeSequence;
            if (doubleAt)
            {
                NextChar();
            }

            // if the next character is a hyphen, then we're going to want to pull it off and see if the
            // NEXT token is an identifier. If it's not, we'll stuff the hyphen back into the read buffer.
            bool startsWithHyphen = m_currentChar == '-';
            if (startsWithHyphen)
            {
                NextChar();
            }

            string ident = GetIdent();
            if (ident != null)
            {
                // if this started with a hyphen, then we need to add it to the start of our identifier now
                if (startsWithHyphen)
                {
                    ident = '-' + ident;
                }

                switch (ident.ToUpperInvariant())
                {
                    case "IMPORT":
                        tokenType = TokenType.ImportSymbol;
                        break;
                    case "SUPPORTS":
                        tokenType = TokenType.Supports;
                        break;

                    case "PAGE":
                        tokenType = TokenType.PageSymbol;
                        break;

                    case "MEDIA":
                        tokenType = TokenType.MediaSymbol;
                        break;

                    case "CONTAINER":
                        tokenType = TokenType.ContainerSymbol;
                        break;

                    case "LAYER":
                        tokenType = TokenType.LayerSymbol;
                        break;

                    case "SCOPE":
                        tokenType = TokenType.ScopeSymbol;
                        break;

                    case "FONT-FACE":
                        tokenType = TokenType.FontFaceSymbol;
                        break;

                    case "CHARSET":
                        tokenType = TokenType.CharacterSetSymbol;
                        break;

                    case "NAMESPACE":
                        tokenType = TokenType.NamespaceSymbol;
                        break;

                    case "TOP-LEFT-CORNER":
                        tokenType = TokenType.TopLeftCornerSymbol;
                        break;

                    case "TOP-LEFT":
                        tokenType = TokenType.TopLeftSymbol;
                        break;

                    case "TOP-CENTER":
                        tokenType = TokenType.TopCenterSymbol;
                        break;

                    case "TOP-RIGHT":
                        tokenType = TokenType.TopRightSymbol;
                        break;

                    case "TOP-RIGHT-CORNER":
                        tokenType = TokenType.TopRightCornerSymbol;
                        break;

                    case "BOTTOM-LEFT-CORNER":
                        tokenType = TokenType.BottomLeftCornerSymbol;
                        break;

                    case "BOTTOM-LEFT":
                        tokenType = TokenType.BottomLeftSymbol;
                        break;

                    case "BOTTOM-CENTER":
                        tokenType = TokenType.BottomCenterSymbol;
                        break;

                    case "BOTTOM-RIGHT":
                        tokenType = TokenType.BottomRightSymbol;
                        break;

                    case "BOTTOM-RIGHT-CORNER":
                        tokenType = TokenType.BottomRightCornerSymbol;
                        break;

                    case "LEFT-TOP":
                        tokenType = TokenType.LeftTopSymbol;
                        break;

                    case "LEFT-MIDDLE":
                        tokenType = TokenType.LeftMiddleSymbol;
                        break;

                    case "LEFT-BOTTOM":
                        tokenType = TokenType.LeftBottomSymbol;
                        break;

                    case "RIGHT-TOP":
                        tokenType = TokenType.RightTopSymbol;
                        break;

                    case "RIGHT-MIDDLE":
                        tokenType = TokenType.RightMiddleSymbol;
                        break;

                    case "RIGHT-BOTTOM":
                        tokenType = TokenType.RightBottomSymbol;
                        break;

                    case "KEYFRAMES":
                    case "-MS-KEYFRAMES":
                    case "-MOZ-KEYFRAMES":
                    case "-WEBKIT-KEYFRAMES":
                        tokenType = TokenType.KeyFramesSymbol;
                        break;

                    default:
                        tokenType = TokenType.AtKeyword;
                        break;
                }
            }
            else if (startsWithHyphen)
            {
                // we didn't find an identifier after the "@-".
                // we're going to return a character token for the @, but we need to push the hyphen
                // back into the read buffer for next time
                PushChar('-');
            }

            if (doubleAt)
            {
                ident = "@" + (ident ?? string.Empty);
            }

            return new CssToken(tokenType, '@' + (ident ?? string.Empty), m_context);
        }

        CssToken ScanImportant()
        {
            CssToken token = null;
            NextChar();

            string w = GetW();
            var ident = GetIdent();
            if (string.Equals(ident, "important", StringComparison.OrdinalIgnoreCase))
            {
                token = new CssToken(TokenType.ImportantSymbol, "!important", m_context)
                { RawText = "!" + w + ident };
            }
            else if (ident != null)
            {
                // Match a complete identifier, not the prefix of !importantx.
                PushString(ident);
            }
            // if the token is still null but we had found some whitespace,
            // we need to push a whitespace char back onto the read-ahead
            if (token == null && w.Length > 0)
            {
                PushChar(' ');
            }

            return (token != null ? token : new CssToken(TokenType.Character, '!', m_context));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity")]
        CssToken ScanUnicodeRange()
        {
            // when called, the current character is the character *after* U+
            CssToken token = null;
            m_scanBuilder.Length = 0;
            m_scanBuilder.Append("U+");

            bool hasQuestions = false;
            int count = 0;
            bool leadingZero = true;
            int firstValue = 0;
            while (m_currentChar != '\0'
                && count < 6
                && (m_currentChar == '?' || (!hasQuestions && IsH(m_currentChar))))
            {
                // if this isn't a leading zero, reset the flag
                if (leadingZero && m_currentChar != '0')
                {
                    leadingZero = false;
                }

                if (m_currentChar == '?')
                {
                    hasQuestions = true;
                    
                    // assume the digit is an "F" for maximum value
                    firstValue = firstValue*16 + HValue('F');
                }
                else
                {
                    firstValue = firstValue*16 + HValue(m_currentChar);
                }

                if (!leadingZero)
                {
                    m_scanBuilder.Append(m_currentChar);
                }

                ++count;
                NextChar();
            }

            if (count > 0)
            {
                // if the unicode value is out of range, throw an error
                if (firstValue < 0 || 0x10ffff < firstValue)
                {
                    // throw an error
                    ReportError(0, CssErrorCode.InvalidUnicodeRange, m_scanBuilder.ToString());
                }

                // if we still have the leading zero flag, then all the numbers were zero
                // and we didn't output any of them.
                if (leadingZero)
                {
                    // add one zero to keep it proper
                    m_scanBuilder.Append('0');
                }

                if (hasQuestions)
                {
                    // if there are question marks, then we're done
                    token = new CssToken(
                        TokenType.UnicodeRange,
                        m_scanBuilder.ToString(),
                        m_context);
                }
                else if (m_currentChar == '-')
                {
                    m_scanBuilder.Append('-');
                    NextChar();

                    count = 0;
                    leadingZero = true;
                    int secondValue = 0;
                    while (m_currentChar != '\0' && count < 6 && IsH(m_currentChar))
                    {
                        // if this isn't a leading zero, reset the flag
                        if (leadingZero && m_currentChar != '0')
                        {
                            leadingZero = false;
                        }

                        secondValue = secondValue * 16 + HValue(m_currentChar);

                        if (!leadingZero)
                        {
                            m_scanBuilder.Append(m_currentChar);
                        }

                        ++count;
                        NextChar();
                    }

                    if (count > 0)
                    {
                        // if we still have the leading zero flag, then all the numbers were zero
                        // and we didn't output any of them.
                        if (leadingZero)
                        {
                            // add one zero to keep it proper
                            m_scanBuilder.Append('0');
                        }

                        // check to make sure the second value is within range
                        // AND is greater than the first
                        if (secondValue < 0 || 0x10ffff < secondValue
                            || firstValue >= secondValue)
                        {
                            // throw an error
                            ReportError(0, CssErrorCode.InvalidUnicodeRange, m_scanBuilder.ToString());
                        }

                        token = new CssToken(
                            TokenType.UnicodeRange,
                            m_scanBuilder.ToString(),
                            m_context);
                    }
                }
                else
                {
                    // single code-point with at least one character
                    token = new CssToken(
                        TokenType.UnicodeRange,
                        m_scanBuilder.ToString(),
                        m_context);
                }
            }

            // if we don't hve a unicode range,
            // we need to return an ident token from the U we already scanned
            if (token == null)
            {
                // push everything back onto the buffer
                PushString(m_scanBuilder.ToString());
                token = ScanIdent();
            }

            return token;
        }

        CssToken ScanUrl()
        {
            CssToken token = null;
            if (PeekChar() == '+')
            {
                NextChar(); // now current is the +
                NextChar(); // now current is the first character after the +
                token = ScanUnicodeRange();
            }
            else if (ReadString("URL("))
            {
                m_scanBuilder.Length = 0;
                m_scanBuilder.Append("url(");

                GetW();

                string url = GetString();
                if (url == null)
                {
                    url = GetUrl();
                }

                if (url != null)
                {
                    m_scanBuilder.Append(url);
                    GetW();
                    if (m_currentChar == ')')
                    {
                        m_scanBuilder.Append(')');
                        NextChar();

                        token = new CssToken(
                          TokenType.Uri,
                          m_scanBuilder.ToString(),
                          m_context
                          );
                    }
                }
            }
            return (token != null ? token : ScanIdent());
        }

        CssToken ScanNum(bool reduceZeros)
        {
            CssToken token = null;
            string num = GetNum();
            if (num != null)
            {
                if (m_currentChar == '%')
                {
                    NextChar();

                    // let's always keep the percentage on the number, even if it's
                    // zero -- some things require it (like the rgb function)
                    token = new CssToken(
                      TokenType.Percentage,
                      num + '%',
                      m_context
                      );

                    // and make sure the "raw number" we keep has it as well
                    m_rawNumber += '%';
                }
                else
                {
                    string dimen = GetIdent();
                    if (dimen == null)
                    {
                        // if there is no identifier, it's a num.
                        token = new CssToken(TokenType.Number, num, m_context);
                    }
                    else
                    {
                        // add the dimension to the raw number
                        m_rawNumber += dimen;

                        // classify the dimension type
                        TokenType tokenType = TokenType.Dimension;
                        switch (dimen.ToUpperInvariant())
                        {
                            case "CAP":         // cap height of the element's font
                            case "CH":          // width of the zero glyph in the element's font
                            case "EM":          // font-size of the element
                            case "EX":          // x-height of the element's font
                            case "IC":          // average advance measure of CJK water ideograph
                            case "LH":          // line height of the element
                            case "REM":         // font-size of the root element
                            case "RCAP":        // cap height of the root element's font
                            case "RCH":         // width of the zero glyph in the root element's font
                            case "REX":         // x-height of the root element's font
                            case "RIC":         // average advance measure of CJK water ideograph in the root font
                            case "RLH":         // line height of the root element
                            case "DVB":         // dynamic viewport block size
                            case "DVH":         // dynamic viewport height
                            case "DVI":         // dynamic viewport inline size
                            case "DVMAX":       // dynamic viewport maximum size
                            case "DVMIN":       // dynamic viewport minimum size
                            case "DVW":         // dynamic viewport width
                            case "LVB":         // large viewport block size
                            case "LVH":         // large viewport height
                            case "LVI":         // large viewport inline size
                            case "LVMAX":       // large viewport maximum size
                            case "LVMIN":       // large viewport minimum size
                            case "LVW":         // large viewport width
                            case "SVB":         // small viewport block size
                            case "SVH":         // small viewport height
                            case "SVI":         // small viewport inline size
                            case "SVMAX":       // small viewport maximum size
                            case "SVMIN":       // small viewport minimum size
                            case "SVW":         // small viewport width
                            case "VB":          // viewport's block size
                            case "VH":          // viewport's height
                            case "VI":          // viewport's inline size
                            case "VM":          // viewport width or height, whichever is smaller of the two (use VMIN)
                            case "VMAX":        // maximum of the viewport's height and width
                            case "VMIN":        // minimum of the viewport's height and width
                            case "VW":          // viewport's width
                            case "GR":          // grid unit
                            case "GD":          // text grid unit
                                tokenType = TokenType.RelativeLength;
                                break;

                            case "CM":          // centimeters
                            case "MM":          // millimeters
                            case "IN":          // inches (1in == 2.54cm)
                            case "PX":          // pixels (1px == 1/96in)
                            case "PT":          // points (1pt == 1/72in)
                            case "PC":          // picas (1pc == 12pt)
                            case "Q":           // quarter-millimeters
                                tokenType = TokenType.AbsoluteLength;
                                break;

                            case "DEG":         // degrees (360deg == 1 full circle)
                            case "GRAD":        // gradians (400grad == 1 full circle)
                            case "RAD":         // radians (2*pi radians == 1 full circle)
                            case "TURN":        // turns (1turn == 1 full circle)
                                tokenType = TokenType.Angle;
                                break;

                            case "MS":          // milliseconds
                            case "S":           // seconds
                                tokenType = TokenType.Time;
                                break;

                            case "DPI":         // dots per inch
                            case "DPCM":        // dots per centimeter
                            case "DPPX":        // dots per pixel
                            case "X":           // pixels per pixel
                                tokenType = TokenType.Resolution;
                                break;

                            case "HZ":          // hertz
                            case "KHZ":         // kilohertz
                                tokenType = TokenType.Frequency;
                                break;

                            case "DB":          // decibel
                            case "ST":          // semitones
                                tokenType = TokenType.Speech;
                                break;
                            case "FR":          // fraction of available space
                                tokenType = TokenType.Fraction;
                                break;
                        }

                        // if the number is zero, it really doesn't matter what the dimensions are so we can remove it
                        // EXCEPT for Angles, Times, Frequencies, and Resolutions - they should not get their units
                        // stripped, since we can only do that for LENGTHS as per the specs.
                        // And percentages, since 0% is the same as 0. (true?)
                        // ALSO, if we don't recognize the dimension, leave it -- it could be a browser hack or some
                        // other intentional construct.
                        if (num == "0" 
                            && reduceZeros
                            && tokenType != TokenType.Dimension
                            && tokenType != TokenType.Angle
                            && tokenType != TokenType.Time
                            && tokenType != TokenType.Frequency
                            && tokenType != TokenType.Resolution
                            && tokenType != TokenType.Fraction)
                        {
                            token = new CssToken(TokenType.Number, num, m_context);
                        }
                        else
                        {
                            token = new CssToken(tokenType, num + dimen, m_context);
                        }
                    }
                }
            }
            else if (m_currentChar == '.')
            {
                token = new CssToken(TokenType.Character, '.', m_context);
                NextChar();
            }
            else
            {
                // this function is only called when the first character is 
                // a digit or a period. So this block should never execute, since
                // a digit will produce a num, and if it doesn't, the previous block
                // picks up the period.
                ReportError(1, CssErrorCode.UnexpectedNumberCharacter, m_currentChar);
            }

            if (token != null)
                token.RawText = m_rawNumber;
            return token;
        }

        CssToken ScanIdent()
        {
            CssToken token = null;

            string ident = GetIdent();
            if (ident != null)
            {
                if (m_currentChar == '(')
                {
                    NextChar();

                    var tokenType = TokenType.Function;
                    // TODO: Refactor to shared TokenType of "PsuedoWithNested"
                    if (ident.Equals("not", StringComparison.OrdinalIgnoreCase))
                    {
                        tokenType = TokenType.Not;
                    }
                    else if (ident.Equals("any", StringComparison.OrdinalIgnoreCase))
                    {
                        tokenType = TokenType.Any;
                    }
                    else if (ident.Equals("matches", StringComparison.OrdinalIgnoreCase))
                    {
                        tokenType = TokenType.Matches;
                    }
                    else if (ident.Equals("has", StringComparison.OrdinalIgnoreCase))
                    {
                        tokenType = TokenType.Has;
                    }
                    else if (ident.Equals("is", StringComparison.OrdinalIgnoreCase))
                    {
                        tokenType = TokenType.Is;
                    }
                    else if (ident.Equals("where", StringComparison.OrdinalIgnoreCase))
                    {
                        tokenType = TokenType.Where;
                    }

                    token = new CssToken(tokenType, ident + '(', m_context);
                }
                else if (string.Compare(ident, "progid", StringComparison.OrdinalIgnoreCase) == 0 && m_currentChar == ':')
                {
                    NextChar();
                    token = ScanProgId();
                }
                else if (ident.Equals("of", StringComparison.OrdinalIgnoreCase) && m_currentChar == ' ')
                {
                    NextChar();
                    token = new CssToken(TokenType.Of, " " + ident + " ", m_context);
                }
                else
                {
                    token = new CssToken(TokenType.Identifier, ident, m_context);
                }
            }

            // if we failed somewhere in the processing...
            if (ident == null)
            {
                if (m_currentChar != '\0')
                {
                    // create a character token
                    token = new CssToken(TokenType.Character, m_currentChar, m_context);
                    NextChar();
                }
            }
            return token;
        }

        CssToken ScanProgId()
        {
            CssToken token = null;
            m_scanBuilder.Length = 0;
            m_scanBuilder.Append("progid:");
            string ident = GetIdent();
            while (ident != null)
            {
                m_scanBuilder.Append(ident);
                if (m_currentChar == '.')
                {
                    m_scanBuilder.Append('.');
                    NextChar();
                }
                ident = GetIdent();
            }
            if (m_currentChar == '(')
            {
                m_scanBuilder.Append('(');
                NextChar();

                token = new CssToken(TokenType.ProgId, m_scanBuilder.ToString(), m_context);
            }
            else
            {
                ReportError(1, CssErrorCode.ExpectedOpenParenthesis);
            }
            return token;
        }

        #endregion

        #region Is... methods

        static bool IsSpace(char ch)
        {
            switch (ch)
            {
                case ' ':
                case '\t':
                case '\r':
                case '\n':
                case '\f':
                    return true;

                default:
                    return false;
            }
        }

        static int HValue(char ch)
        {
            if ('0' <= ch && ch <= '9')
            {
                return ch - '0';
            }
            if ('a' <= ch && ch <= 'f')
            {
                return (ch - 'a') + 10;
            }
            if ('A' <= ch && ch <= 'F')
            {
                return (ch - 'A') + 10;
            }
            return 0;
        }

        public static bool IsH(char ch)
        {
            return (
              ('0' <= ch && ch <= '9')
              || ('a' <= ch && ch <= 'f')
              || ('A' <= ch && ch <= 'F')
              );
        }

        static bool IsD(char ch)
        {
            return ('0' <= ch && ch <= '9');
        }

        static bool IsNonAscii(char ch)
        {
            return (128 <= ch && ch <= 65535);
        }

        internal static bool IsNmStart(char ch)
        {
            return (ch == '_')
                || ('a' <= ch && ch <= 'z')
                || ('A' <= ch && ch <= 'Z')
                || IsNonAscii(ch);
        }

        internal static bool IsNmChar(char ch)
        {
            return (ch == '-')
                || (ch == '_')
                || ('0' <= ch && ch <= '9')
                || ('a' <= ch && ch <= 'z')
                || ('A' <= ch && ch <= 'Z')
                || IsNonAscii(ch);
        }

        /* MIGHT be useful later 
        internal static bool IsValidIdentifier(string ident)
        {
            if (ident.IsNullOrWhiteSpace())
            {
                return false;
            }

            // if there is an initial hyphen, then we need to skip it
            var index = ident[0] == '-' ? 1 : 0;

            // must start with a "start" character
            if (!IsNmStart(ident[index++]))
            {
                return false;
            }

            // from here on out, it needs to be filled in with valid char characters
            while(index < ident.Length)
            {
                if (!IsNmChar(ident[index++]))
                {
                    return false;
                }
            }

            return true;
        }*/

        /// <summary>
        /// Determines whether a given string is a valid vendor prefix. No hyphens allowed.
        /// </summary>
        /// <param name="prefix"></param>
        /// <returns></returns>
        internal static bool IsValidVendorPrefix(string prefix)
        {
            if (prefix.IsNullOrWhiteSpace())
            {
                return false;
            }

            // first letter has to be an identifier start character
            if (!IsNmStart(prefix[0]))
            {
                return false;
            }

            // the rest have to be regular name characters, but NOT a hyphen
            for (var index = 1; index < prefix.Length; ++index)
            {
                var ch = prefix[index];
                if (ch == '-' || !IsNmChar(ch))
                {
                    return false;
                }
            }

            return true;
        }

        #endregion

        #region Get... methods

        /// <summary>
        /// Given the current character is a %, see if it's followed by a syntax
        /// that creates a valid replacement token. If so, return the token text.
        /// </summary>
        /// <param name="advancePastDelimiter">if true, the current char is the delimiter and needs to be advanced; 
        /// false means we are already at the next character and shouldn't advance</param>
        /// <returns>valid token text, or null</returns>
        string GetReplacementToken(bool advancePastDelimiter)
        {
            var sb = StringBuilderPool.Acquire();
            try
            {
                var foundToken = false;
                var previousCurrent = m_currentChar;
                if (advancePastDelimiter)
                {
                    NextChar();
                }

                var name = GetName();
                while (name != null)
                {
                    sb.Append(name);
                    if (m_currentChar == '.')
                    {
                        // try getting another name, loop
                        sb.Append('.');
                        NextChar();
                        name = GetName();
                        if (name != null)
                        {
                            continue;
                        }
                    }
                    else if (m_currentChar == ':')
                    {
                        // possibly ending with a fallback class identifier
                        NextChar();
                        sb.Append(':');
                        sb.Append(GetName());

                        // and MUST be followed by the closing percent delimiter
                        if (m_currentChar == '%')
                        {
                            // found a valid replacement
                            // create a new token to encompass the entire replacement token
                            NextChar();
                            sb.Append('%');
                            foundToken = true;
                            break;
                        }
                    }
                    else if (m_currentChar == '%')
                    {
                        // found a valid replacement
                        // create a new token to encompass the entire replacement token
                        NextChar();
                        sb.Append('%');
                        foundToken = true;
                        break;
                    }

                    // NOPE
                    PushString(sb.ToString());
                    break;
                }

                if (!foundToken)
                {
                    // we didn't find anything; we need to make sure we set the current 
                    // token back to where we started
                    m_currentChar = previousCurrent;
                }

                return foundToken ? '%' + sb.ToString() : null;
            }
            finally
            {
                sb.Release();
            }
        }

        /// <summary>
        /// returns the VALUE of a unicode number, up to six hex digits
        /// </summary>
        /// <returns>int value representing up to 6 hex digits</returns>
        int GetUnicodeEncodingValue(out bool follwedByWhitespace)
        {
            int unicodeValue = 0;

            // loop for no more than 6 hex characters
            int count = 0;
            while (m_currentChar != '\0' && count++ < 6 && IsH(m_currentChar))
            {
                unicodeValue = (unicodeValue * 16) + HValue(m_currentChar);
                NextChar();
            }

            // if there is a space character afterwards, skip it
            // (but only skip one space character if present)
            follwedByWhitespace = IsSpace(m_currentChar);
            if (follwedByWhitespace)
            {
                if (m_currentChar == '\r' && PeekChar() == '\n') NextChar();
                NextChar();
            }

            return unicodeValue;
        }

        string GetUnicode()
        {
            string unicode = null;
            if (m_currentChar == '\\')
            {
                char ch = PeekChar();
                if (!this.DecodeEscapes && IsH(ch))
                {
                    // A hex escape consumes up to six digits and one following
                    // whitespace character (CRLF counts as one). Keep that
                    // terminator inside the token, distinct from real whitespace.
                    var escape = new StringBuilder("\\");
                    NextChar();
                    for (var count = 0; count < 6 && IsH(m_currentChar); count++)
                    {
                        escape.Append(m_currentChar);
                        NextChar();
                    }
                    if (IsSpace(m_currentChar))
                    {
                        escape.Append(' ');
                        if (m_currentChar == '\r' && PeekChar() == '\n') NextChar();
                        NextChar();
                    }
                    return escape.ToString();
                }
                if (this.DecodeEscapes && IsH(ch))
                {
                    // let's actually decode the escapes so another encoding
                    // format might actually save us some space.
                    // skip over the slash
                    NextChar();

                    // decode the hexadecimal digits at the current character point,
                    // up to six characters
                    bool followedByWhitespace;
                    int unicodeValue = GetUnicodeEncodingValue(out followedByWhitespace);
                    // Keep escaped zero spelling for legacy hacks such as
                    // \0screen. It still represents U+FFFD in CSS; never emit
                    // a literal NUL or let a following hex digit join the escape.
                    if (unicodeValue == 0)
                        return followedByWhitespace || IsH(m_currentChar) ? @"\0 " : @"\0";
                    // CSS escapes represent scalar values independently. Invalid
                    // values become U+FFFD; two surrogate escapes are not a pair.
                    if (unicodeValue > 0x10ffff
                        || (0xd800 <= unicodeValue && unicodeValue <= 0xdfff))
                        unicodeValue = 0xfffd;
                    if (unicodeValue == 0x5c || unicodeValue == 0x20)
                    {
                        // okay, we have an escaped backslash or space. Ideally, if we were making an interpreter,
                        // this sequence would return the decoded "\" or " " character. HOWEVER, because we're NOT
                        // interpreting this code and instead trying to produce the equivalent source output,
                        // we need to SPECIAL CASE these escape sequences so that they always gets reproduced
                        // as "\5c" or "\20" in our output -- because we will not escape the "\" or " " characters 
                        // because they might be part of an actual escape sequence.
                        // So just return the escaped sequence as-is and don't forget to keep any whitespace that
                        // may follow.
                        unicode = (followedByWhitespace ? @"\{0:x} " : @"\{0:x}").FormatInvariant(unicodeValue);
                    }
                    else
                    {
                        unicode = char.ConvertFromUtf32(unicodeValue);
                    }
                }
            }
            return unicode;
        }

        string GetEscape()
        {
            string escape = GetUnicode();
            if (escape == null && m_currentChar == '\\')
            {
                char ch = PeekChar();
                if ((' ' <= ch && ch <= '~')
                  || IsNonAscii(ch))
                {
                    NextChar();
                    NextChar();
                    return "\\" + ch;
                }
            }
            return escape;
        }

        string GetNmStart()
        {
            string nmStart = GetEscape();
            if (nmStart == null)
            {
                if (IsNonAscii(m_currentChar)
                  || (m_currentChar == '_')
                  || (m_currentChar == '-') // CSS variables start with double dash
                  || ('a' <= m_currentChar && m_currentChar <= 'z')
                  || ('A' <= m_currentChar && m_currentChar <= 'Z'))
                {
                    // actually, CSS1 and CSS2 don't allow underscores in
                    // identifier names, especially not the first character
                    if (m_currentChar == '_')
                    {
                        ReportError(
                          4,
                          CssErrorCode.UnderscoreNotValid
                          );
                    }

                    nmStart = char.ToString(m_currentChar);
                    NextChar();
                }
            }
            return nmStart;
        }

        string GetNmChar()
        {
            string nmChar = GetEscape();
            if (nmChar == null)
            {
                if (IsNmChar(m_currentChar))
                {
                    // actually, CSS1 and CSS2 don't allow underscores in
                    // identifier names.
                    if (m_currentChar == '_')
                    {
                        ReportError(
                          4,
                          CssErrorCode.UnderscoreNotValid
                          );
                    }
                    nmChar = char.ToString(m_currentChar);
                    NextChar();
                }
            }
            return nmChar;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity")]
        string GetString()
        {
            string str = null;
            if (m_currentChar == '\'' || m_currentChar == '"')
            {
                char delimiter = m_currentChar;
                NextChar();

                m_literalBuilder.Length = 0;
                m_literalBuilder.Append(delimiter);

                while (m_currentChar != '\0' && m_currentChar != delimiter)
                {
                    str = GetEscape();
                    if (str != null)
                    {
                        // if this is a one-character string, and that one character
                        // if the same as our string delimiter, then this was probably
                        // a unicode-encoded character. We will need to escape it in the
                        // output or the string will be invalid.
                        if (str.Length == 1 && str[0] == delimiter)
                        {
                            // instead of escaping it as unicode again (\22 or \27), we
                            // can save a byte by encoding is as \" or \'
                            str = "\\" + delimiter;
                        }
                        m_literalBuilder.Append(str);
                    }
                    else if (IsNonAscii(m_currentChar))
                    {
                        m_literalBuilder.Append(m_currentChar);
                        NextChar();
                    }
                    else if (m_currentChar == '\\')
                    {
                        NextChar();
                        str = GetNewline();
                        if (str != null)
                        {
                            // new-lines in strings are "for aesthetic or other reasons,"
                            // but are not actually part of the string. We can remove
                            // then to crunch the string a bit.
                            //sb.Append( '\\' );
                            //sb.Append( str );
                        }
                        else
                        {
                            // unexpected escape sequence
                            ReportError(
                              0,
                              CssErrorCode.UnexpectedEscape, m_currentChar
                              );
                        }
                    }
                    else if ((m_currentChar == ' ')
                      || (m_currentChar == '\t')
                      || (m_currentChar == '!')
                      || (m_currentChar == '#')
                      || (m_currentChar == '$')
                      || (m_currentChar == '%')
                      || (m_currentChar == '&')
                      || ('(' <= m_currentChar && m_currentChar <= '~')
                      || (m_currentChar == (delimiter == '"' ? '\'' : '"')))
                    {
                        // save the current character, add it to the builder we are keeping,
                        // and get the next character
                        var ch = m_currentChar;
                        m_literalBuilder.Append(m_currentChar);
                        NextChar();

                        // if we are allowing embedded ASP.NET blocks and that last character ws
                        // a less-than character and the current character is a percent...
                        if (AllowEmbeddedAspNetBlocks 
                            && ch == '<'
                            && m_currentChar == '%')
                        {
                            // we have the start of an ASP.NET block. Skip to the end of that block, which
                            // is determined by a closing "%>" string. When this function returns, the current
                            // character should be the first character AFTER the %>
                            SkipAspNetBlock();
                        }
                    }
                    else if (m_currentChar == '\n'
                        || m_currentChar == '\r' || m_currentChar == '\f')
                    {
                        // unterminated string
                        GotEndOfLine = true;
                        ReportError(
                          0,
                          CssErrorCode.UnterminatedString, m_literalBuilder.ToString()
                          );
                        // add the newline to the string so it will line-break in the output
                        m_literalBuilder.AppendLine();

                        // skip the block of whitespace we just encountered so that the current
                        // character will be the first non-whitespace character after the bogus
                        // string
                        while (IsSpace(m_currentChar))
                        {
                            NextChar();
                        }
                        // return early
                        return m_literalBuilder.ToString();
                    }
                    else
                    {
                        // Other code points, including control characters, are
                        // ordinary string content in CSS Syntax. Always advance.
                        m_literalBuilder.Append(m_currentChar);
                        NextChar();
                    }
                }
                if (m_currentChar == delimiter)
                {
                    m_literalBuilder.Append(delimiter);
                    NextChar(); // pass delimiter
                }
                else if (m_currentChar == '\0')
                {
                    // CSS recovers EOF inside a string as a string token, unlike
                    // an unescaped newline (which returns a bad-string token above).
                    ReportError(0, CssErrorCode.UnterminatedString, m_literalBuilder.ToString());
                    m_literalBuilder.Append(delimiter);
                }
                str = m_literalBuilder.ToString();
            }
            return str;
        }

        void SkipAspNetBlock()
        {
            // add the current character (should be the % character from the <% opening)
            m_literalBuilder.Append(m_currentChar);

            // loop until we find the %> closing sequence, adding everything inbetween to the string builder
            NextChar();

            var mightBeClosing = false;
            while (m_currentChar != '\0')
            {
                if (m_currentChar == '%')
                {
                    // might be the first character of a closing sequence
                    mightBeClosing = true;
                }
                else if (mightBeClosing && m_currentChar == '>')
                {
                    // we found hte closing sequence.
                    // output the closing >, advance the character pointer, and bail
                    m_literalBuilder.Append(m_currentChar);
                    NextChar();
                    break;
                }
                else
                {
                    // nah -- not a closing sequence
                    mightBeClosing = false;
                }

                m_literalBuilder.Append(m_currentChar);
                NextChar();
            }
        }

        string GetIdent()
        {
            string ident = GetNmStart();
            if (ident != null)
            {
                m_literalBuilder.Length = 0;
                m_literalBuilder.Append(ident);
                while (m_currentChar != '\0' && (ident = GetNmChar()) != null)
                {
                    m_literalBuilder.Append(ident);
                }
                ident = m_literalBuilder.ToString();
            }
            return ident;
        }

        string GetName()
        {
            string name = GetNmChar();
            if (name != null)
            {
                m_literalBuilder.Length = 0;
                m_literalBuilder.Append(name);
                while (m_currentChar != '\0' && (name = GetNmChar()) != null)
                {
                    m_literalBuilder.Append(name);
                }
                name = m_literalBuilder.ToString();
            }
            return name;
        }

        string GetNum()
        {
            string num = null;
            string units = null;
            string fraction = null;
            bool hasDecimalPoint = false;

            if (IsD(m_currentChar))
            {
                m_literalBuilder.Length = 0;
                m_literalBuilder.Append(m_currentChar);
                NextChar();
                while (IsD(m_currentChar))
                {
                    m_literalBuilder.Append(m_currentChar);
                    NextChar();
                }
                units = m_literalBuilder.ToString();
            }
            if (m_currentChar == '.')
            {
                if (IsD(PeekChar()))
                {
                    hasDecimalPoint = true;
                    // move over the decimal point
                    NextChar();

                    m_literalBuilder.Length = 0;
                    // check for extra digits
                    while (IsD(m_currentChar))
                    {
                        m_literalBuilder.Append(m_currentChar);
                        NextChar();
                    }
                    fraction = m_literalBuilder.ToString();
                }
                else if (units != null)
                {
                    // REVIEW: it looks like there must be at least one digit
                    // after a decimal point, but let's let it slack a bit and
                    // let decimal point be a part of a number if it starts with
                    // digits
                    hasDecimalPoint = true;
                    ReportError(
                      2,
                      CssErrorCode.DecimalNoDigit
                      );
                    fraction = string.Empty;
                    NextChar();
                }
            }
            if (units != null || fraction != null)
            {
                // get the raw number. This SHOULD match the input exactly
                var exponent = string.Empty;
                if (m_currentChar == 'e' || m_currentChar == 'E')
                {
                    var marker = m_currentChar;
                    var next = PeekChar();
                    if (IsD(next))
                    {
                        exponent = marker.ToString();
                        NextChar();
                    }
                    else if (next == '+' || next == '-')
                    {
                        NextChar();
                        if (IsD(PeekChar()))
                        {
                            exponent = marker.ToString() + m_currentChar;
                            NextChar();
                        }
                        else
                        {
                            PushChar(marker);
                        }
                    }
                    if (exponent.Length > 0)
                    {
                        while (IsD(m_currentChar))
                        {
                            exponent += m_currentChar;
                            NextChar();
                        }
                    }
                }
                m_rawNumber = (units ?? "")
                    + (hasDecimalPoint ? "." : "")
                    + (fraction ?? "") + exponent;

                //if (m_collapseNumbers)
                {
                    if (units != null)
                    {
                        // remove leading zeros from units
                        units = s_leadingZeros.Replace(units, "$1");
                    }
                    if (fraction != null)
                    {
                        // remove trailing zeros from fraction
                        fraction = s_trailingZeros.Replace(fraction, "$1");
                        // if the results is just a single zero, we're going
                        // to ignore the fractional part altogether
                        if (fraction == "0" || fraction.Length == 0)
                        {
                            fraction = null;
                        }
                    }
                    // if we have a fractional part and the units is zero, then
                    // we're going to ignore the units
                    if (fraction != null && units == "0")
                    {
                        units = null;
                    }

                    if (fraction == null)
                    {
                        num = units;

                        // if the fraction is null and the units is null, then
                        // we must have a zero, because we wouldn't have come into
                        // this block is one or the other wasn't null before we 
                        // started stripping zeros.
                        if (num == null)
                        {
                            num = "0";
                        }
                    }
                    else
                    {
                        num = units + '.' + fraction;
                    }
                }
                num += exponent;
            }
            return num;
        }

        string GetUrl()
        {
            m_literalBuilder.Length = 0;
            while (m_currentChar != '\0')
            {
                string escape = GetEscape();
                if (escape != null)
                {
                    m_literalBuilder.Append(escape);
                }
                else if (IsNonAscii(m_currentChar)
                    || (m_currentChar == '!')
                    || (m_currentChar == '#')
                    || (m_currentChar == '$')
                    || (m_currentChar == '%')
                    || (m_currentChar == '&')
                    || ('*' <= m_currentChar && m_currentChar <= '~'))
                {
                    m_literalBuilder.Append(m_currentChar);
                    NextChar();
                }
                else
                {
                    break;
                }
            }
            return m_literalBuilder.ToString();
        }

        string GetW()
        {
            string w = string.Empty;
            if (IsSpace(m_currentChar))
            {
                w = " ";
                NextChar();
                while (IsSpace(m_currentChar))
                {
                    NextChar();
                }
            }
            return w;
        }

        string GetNewline()
        {
            string nl = null;
            switch (m_currentChar)
            {
                case '\n':
                    NextChar();
                    nl = "\n";
                    break;

                case '\f':
                    NextChar();
                    nl = "\f";
                    break;

                case '\r':
                    NextChar();
                    if (m_currentChar == '\n')
                    {
                        NextChar();
                        nl = "\r\n";
                    }
                    else
                    {
                        nl = "\r";
                    }
                    break;

                default:
                    break;
            }
            return nl;
        }

        #endregion

        #region NextChar, Peek..., Push...

        void NextChar()
        {
            if (m_readAhead != null)
            {
                m_currentChar = m_readAhead[0];
                if (m_readAhead.Length == 1)
                {
                    m_readAhead = null;
                }
                else
                {
                    m_readAhead = m_readAhead.Substring(1);
                }

                // REVIEW: we don't handle pushing newlines back into buffer
                m_context.End.NextChar();
            }
            else
            {
                int ch = m_reader.Read();
                if (ch < 0)
                {
                    m_currentChar = '\0';
                }
                else
                {
                    // We increment the line only on the next character so
                    // that the new line doesn't start on a `\n` which will
                    // not be accurate when parsing a directive followed by `\r\n`
                    if (addNewLine)
                    {
                        m_context.End.NextLine();
                        addNewLine = false;
                    }

                    m_currentChar = (char)ch;
                    switch (m_currentChar)
                    {
                        case '\n':
                        case '\f':
                            addNewLine = true;
                            break;

                        case '\r':
                            if (PeekChar() != '\n')
                            {
                                addNewLine = true;
                            }
                            break;

                        default:
                            m_context.End.NextChar();
                            break;
                    }
                }
            }
        }

        public char PeekChar()
        {
            if (m_readAhead != null)
            {
                return m_readAhead[0];
            }

            int ch = m_reader.Peek();
            if (ch < 0)
            {
                return '\0';
            }

            return (char)ch;
        }

        // case-INsensitive string at the current location in the input stream
        bool ReadString(string str)
        {
            // if the first character doesn't match, then we
            // know we're not the string, and we don't have to
            // push anything back on the stack because we haven't
            // gone anywhere yet
            if (char.ToUpperInvariant(m_currentChar) != char.ToUpperInvariant(str[0]))
            {
                return false;
            }

            // if we get far enough in the match, we'll start queuing up the 
            // matched characters so far, in case we end up not matching and need
            // to push them back in the read-ahead queue.
            StringBuilder sb = null;
            try
            {
                // we'll start peeking ahead so we have less to push
                // if we fail
                for (int ndx = 1; ndx < str.Length; ++ndx)
                {
                    if (char.ToUpperInvariant(PeekChar()) != char.ToUpperInvariant(str[ndx]))
                    {
                        // not this string. Push what we've matched
                        if (ndx > 1)
                        {
                            if (sb != null)
                            {
                                PushString(sb.ToString());
                            }
                        }
                        return false;
                    }

                    if (sb == null)
                    {
                        // create the string builder -- we need it now.
                        // it won't be longer than the string we're trying to match.
                        sb = StringBuilderPool.Acquire();
                    }

                    sb.Append(m_currentChar);
                    NextChar();
                }
                NextChar();
                return true;
            }
            finally
            {
                sb.Release();
            }
        }

        void PushChar(char ch)
        {
            if (m_readAhead == null)
            {
                m_readAhead = char.ToString(m_currentChar);
                m_currentChar = ch;
            }
            else
            {
                m_readAhead = m_currentChar + m_readAhead;
                m_currentChar = ch;
            }
            // REVIEW: doesn't handle pushing a newline back onto the buffer
            m_context.End.PreviousChar();
        }

        void PushString(string str)
        {
            if (str.Length > 0)
            {
                if (str.Length > 1)
                {
                    m_readAhead = str.Substring(1) + m_currentChar + m_readAhead;
                }
                else
                {
                    m_readAhead = m_currentChar + m_readAhead;
                }
                m_currentChar = str[0];
            }

            // REVIEW: doesn't handle pushing a newline back onto the buffer
            for (int ndx = 0; ndx < str.Length; ++ndx)
            {
                m_context.End.PreviousChar();
            }
        }

        #endregion

        #region Error handling

        void ReportError(int severity, CssErrorCode error, params object[] args)
        {
            // guide: 0 == syntax error
            //        1 == the programmer probably did not intend to do this
            //        2 == this can lead to problems in the future.
            //        3 == this can lead to performance problems
            //        4 == this is just not right

            string message = CssStrings.ResourceManager.GetString(error.ToString(), CssStrings.Culture).FormatInvariant(args);
            OnScannerError(new UglifyError()
                {
                    IsError = severity < 2,
                    Severity = severity,
                    Subcategory = CssStrings.ScannerSubsystem,
                    File = "",
                    ErrorNumber = (int)error,
                    ErrorCode = "CSS{0}".FormatInvariant(((int)error) & (0xffff)),
                    StartLine = m_context.End.Line,
                    StartColumn = m_context.End.Char,
                    Message = message,
                });
        }

        public event EventHandler<ContextErrorEventArgs> ScannerError;

        protected void OnScannerError(UglifyError error)
        {
            if (ScannerError != null)
            {
                ScannerError(this, new ContextErrorEventArgs()
                    {
                        Error = error
                    });
            }
        }

        public event EventHandler<CssScannerContextChangeEventArgs> ContextChange;

        protected void OnContextChange(string fileContext, int line, int column)
        {
            m_context.Reset(line, column);
            if (ContextChange != null)
            {
                ContextChange(this, new CssScannerContextChangeEventArgs(fileContext/*, line, column*/));
            }
        }

        #endregion
    }

    class CssScannerContextChangeEventArgs : EventArgs
    {
        public string FileContext {get; private set;}
        //public int Line {get; private set;}
        //public int Column {get; private set;}

        public CssScannerContextChangeEventArgs(string fileContext/*, int line, int column*/)
        {
            FileContext = fileContext;
            //Line = line;
            //Column = column;
        }
    }
}
