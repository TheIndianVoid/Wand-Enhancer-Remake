using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using WandEnhancer.Core.Js;
using WandEnhancer.Models;

namespace WandEnhancer.Core
{
    internal sealed class EnhancerConfig
    {
        internal sealed class PatchEntry
        {
            public string Name { get; set; } = string.Empty;
            public string[] CandidateFileNames { get; set; }
            public string[] CapabilityHints { get; set; }
            public string[] SearchHints { get; set; }
            public bool Optional { get; set; }
            public bool Applied { get; set; }
            public bool CapabilityDetected { get; set; }
            public bool IsResolved => Applied || (Optional && !CapabilityDetected);
            public Func<JsCursor, JsEdit[]> Locate { get; set; }
        }

        public static Dictionary<EPatchType, PatchEntry[]> GetInstance()
        {
            return new Dictionary<EPatchType, PatchEntry[]>
            {
                [EPatchType.ActivatePro] = new[]
                {
                    new PatchEntry
                    {
                        Name = "AccountProSubscription",
                        SearchHints = new[] { "getUserAccount(){" },
                        Locate = cursor =>
                        {
                            var edits = new List<JsEdit>();

                            var getAccount = cursor.FindFunction("getUserAccount");
                            if (getAccount == null)
                            {
                                return Array.Empty<JsEdit>();
                            }

                            edits.Add(getAccount.WrapReturn(
                                "$0.then(a=>a?Object.assign(a,{flags:(a.flags||0)|512,subscription:a.subscription||{id:\"wand-pro\",period:\"yearly\",status:\"active\",expiresAt:\"2099-12-31T23:59:59.000Z\"}}):a)"));

                            var getFlags = cursor.FindFunction("getUserAccountFlags");
                            if (getFlags != null)
                            {
                                var argMatch = Regex.Match(cursor.Text.Substring(getFlags.Start, Math.Min(64, cursor.Text.Length - getFlags.Start)), @"\((?<arg>[\w$]+)\)");
                                string maskExpr = argMatch.Success ? $"({argMatch.Groups["arg"].Value}&512)" : "512";
                                edits.Add(getFlags.WrapReturn($"($0|{maskExpr})"));
                            }

                            return edits.ToArray();
                        }
                    }
                },

                [EPatchType.DisableUpdates] = new[]
                {
                    new PatchEntry
                    {
                        Name = "DisableUpdateCheck",
                        CandidateFileNames = new[] { "index.js" },
                        SearchHints = new[] { "ACTION_CHECK_FOR_UPDATE" },
                        Locate = cursor =>
                        {
                            var match = Regex.Match(
                                cursor.Text,
                                @"""ACTION_CHECK_FOR_UPDATE"",\(e=>expectUpdateFeedUrl\(e,\(e=>checkForUpdate\(e\)\)\)\)");
                            if (!match.Success)
                            {
                                throw new Exception("ACTION_CHECK_FOR_UPDATE handler not found");
                            }

                            string replacement = PatchPayload.Load("disable-updates");
                            return new[] { new JsEdit(match.Index, match.Index + match.Length, replacement) };
                        }
                    }
                },

                [EPatchType.DevToolsOnF12] = new[]
                {
                    new PatchEntry
                    {
                        Name = "DevToolsF12",
                        CandidateFileNames = new[] { "index.js" },
                        SearchHints = new[] { ".whenReady().then(run)" },
                        Locate = cursor =>
                        {
                            var match = Regex.Match(cursor.Text, @"(?<app>[\w$]+)\.whenReady\(\)\.then\(run\)");
                            if (!match.Success)
                            {
                                throw new Exception("whenReady().then(run) hook not found");
                            }

                            string appVar = match.Groups["app"].Value;
                            string hook = PatchPayload.Load("devtools-f12", "app", appVar);
                            return new[] { new JsEdit(match.Index, match.Index, hook) };
                        }
                    }
                },

                [EPatchType.RemoteWebPanelPreview] = new[]
                {
                    new PatchEntry
                    {
                        Name = "RemoteBridgeBoot",
                        CandidateFileNames = new[] { "index.js" },
                        SearchHints = new[] { ".whenReady().then(run)" },
                        Locate = cursor =>
                        {
                            var match = Regex.Match(cursor.Text, @"(?<app>[\w$]+)\.whenReady\(\)\.then\(run\)");
                            if (!match.Success)
                            {
                                throw new Exception("whenReady().then(run) not found");
                            }

                            string appVar = match.Groups["app"].Value;
                            string replacement = PatchPayload.Load("remote-bridge-boot", "app", appVar);
                            return new[] { new JsEdit(match.Index, match.Index + match.Length, replacement) };
                        }
                    },

                    new PatchEntry
                    {
                        Name = "RemoteBridgeTrainerHooks",
                        SearchHints = new[] { "setCurrentTrainer(" },
                        Locate = cursor =>
                        {
                            var edits = new List<JsEdit>();

                            // 1. setCurrentTrainer(e, t = null)
                            var setTrainer = cursor.FindFunction("setCurrentTrainer");
                            if (setTrainer == null)
                            {
                                return Array.Empty<JsEdit>();
                            }

                            string trainerField = setTrainer.Resolve(@"this\.(?<f>#?[\w$]+)=t", "f");
                            string headerSlice = cursor.Text.Substring(setTrainer.Start, Math.Min(64, cursor.Text.Length - setTrainer.Start));
                            var paramMatch = Regex.Match(headerSlice, @"\((?<info>[\w$]+)\s*,");
                            string trainerInfoVar = paramMatch.Success ? paramMatch.Groups["info"].Value : "e";

                            // Resolve remote source enum from sibling #X(e) handler
                            var setValueMatch = Regex.Match(
                                cursor.Text,
                                @"setValue\([^,]+,[^,]+,(?<src>[\w$.]+),[^)]+\)");
                            if (!setValueMatch.Success)
                            {
                                throw new Exception("Remote setValue source enum not found");
                            }
                            string remoteSource = setValueMatch.Groups["src"].Value;

                            string rendererHook = PatchPayload.Load(
                                "remote-bridge-renderer",
                                "trainer", trainerField,
                                "remoteSource", remoteSource,
                                "trainerInfo", trainerInfoVar);
                            edits.Add(setTrainer.InsertAtStart(rendererHook));

                            string resetHook = PatchPayload.Load("remote-bridge-reset");
                            edits.Add(setTrainer.ReplaceInBody(
                                @"this\." + Regex.Escape(trainerField) + @"=null,void this\.(?<fn>#?[\w$]+)\(\)",
                                $"this.{trainerField}=null{resetHook},void this.${{fn}}()"));

                            // 2. #z() client-state snapshot sync
                            int clientStateCall = cursor.FindCall("send", "\"client-state\"");
                            if (clientStateCall < 0)
                            {
                                throw new Exception("client-state send() call not found");
                            }

                            int clientStateClose = cursor.MatchClose(clientStateCall);
                            var snapshotMatch = Regex.Match(
                                cursor.Text.Substring(clientStateCall, clientStateClose - clientStateCall + 1),
                                @"""client-state"",\{(?<snap>.*)\}");
                            if (!snapshotMatch.Success)
                            {
                                throw new Exception("client-state snapshot object not found");
                            }

                            var syncFn = cursor.EnclosingFunction(clientStateCall);
                            string metadataArg = syncFn != null
                                ? syncFn.Resolve(@"getMetadata\((?<meta>[\w$.]+)\)", "meta")
                                : "c.vO";

                            string syncHook = PatchPayload.Load(
                                "remote-bridge-sync",
                                "snapshot", snapshotMatch.Groups["snap"].Value,
                                "trainer", trainerField,
                                "metadata", metadataArg);
                            edits.Add(new JsEdit(clientStateClose + 1, clientStateClose + 1, syncHook));

                            // 3. onValueSet(...) value-delta streaming
                            int valueChangedCall = cursor.FindCall("send", "\"client-value-changed\"");
                            if (valueChangedCall < 0)
                            {
                                throw new Exception("client-value-changed send() call not found");
                            }

                            var deltaFn = cursor.EnclosingFunction(valueChangedCall);
                            if (deltaFn == null)
                            {
                                throw new Exception("Enclosing value-delta function not found");
                            }

                            string trainerIdExpr = cursor.Text.Contains("trainerId:this.")
                                ? Regex.Match(cursor.Text, @"trainerId:(?<tid>this\.#?[\w$]+)").Groups["tid"].Value
                                : "null";

                            string subCode = PatchPayload.Load("remote-bridge-value-subscription", "trainerId", trainerIdExpr);
                            edits.Add(deltaFn.InsertAtStart(subCode));

                            string changeVar = deltaFn.Resolve(@"onValueSet\((?<chg>[\w$]+)=>\{", "chg");
                            string deltaCode = PatchPayload.Load("remote-bridge-value-delta", "change", changeVar);
                            edits.Add(deltaFn.ReplaceInBody(
                                @"onValueSet\(" + Regex.Escape(changeVar) + @"=>\{",
                                $"onValueSet({changeVar}=>{{{deltaCode}"));

                            return edits.ToArray();
                        }
                    },

                    new PatchEntry
                    {
                        Name = "DisableNativePairing",
                        Optional = true,
                        CapabilityHints = new[] { "isInTraySinceStartup" },
                        SearchHints = new[] { "isInTraySinceStartup" },
                        Locate = cursor =>
                        {
                            var match = Regex.Match(
                                cursor.Text,
                                @"async\s*(?<fn>#?[\w$]+)\((?<arg>[\w$]+)\)\{if\(!\k<arg>\)return;if\(this\.#?[\w$]+\.isInTraySinceStartup\)return;");
                            if (!match.Success)
                            {
                                return Array.Empty<JsEdit>();
                            }

                            int insertPos = match.Index + match.Length;
                            string hook = PatchPayload.Load("disable-native-pairing") + ";";
                            return new[] { new JsEdit(insertPos, insertPos, hook) };
                        }
                    }
                }
            };
        }
    }
}
