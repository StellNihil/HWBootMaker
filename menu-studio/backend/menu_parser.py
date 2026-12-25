"""Parse human-readable UEFI IFR (IFRExtractor RS output) into a menu catalog.

The parser is read-only and keeps firmware strings verbatim. It reconstructs:
FormSets -> Forms -> items (Ref submenus and question opcodes), options,
defaults, VFR variable metadata and the surrounding VFR conditional blocks.

Used by BIOSMenuCore; intentionally no third-party Python dependency.
"""
from __future__ import annotations

from collections import deque
import re


_OPCODES = {
    "FormSet", "Guid", "DefaultStore", "VarStore", "VarStoreEfi", "VarStoreNameValue",
    "VarStoreDevice", "Image", "Form", "Subtitle", "Ref", "OneOf", "CheckBox", "Numeric",
    "OrderedList", "Password", "String", "Date", "Time", "Action", "Text", "ResetButton",
    "Goto", "InconsistentIf", "SuppressIf", "GrayOutIf", "DisableIf", "NoSubmitIf", "End",
    "OneOfOption", "Default", "Read", "Write", "EqIdVal", "EqIdValList", "EqIdId", "And", "Or",
    "Not", "True", "False", "Equal", "GreaterThan", "LessThan", "GreaterEqual", "LessEqual",
    "BitWiseAnd", "BitWiseOr", "BitWiseNot", "Value", "Security", "Label", "Rule", "Map",
    "QuestionRef1", "QuestionRef2", "StringId", "Ref2", "DateOption", "TimeOption", "Refresh",
    "RefreshGuid", "WarningIf", "Uint8", "Uint16", "Uint32", "Uint64", "Dup", "Match",
}
_CONDITIONALS = {"SuppressIf", "GrayOutIf", "DisableIf", "InconsistentIf", "NoSubmitIf", "WarningIf"}
_QUESTIONS = {"OneOf", "CheckBox", "Numeric", "OrderedList", "Password", "String", "Date", "Time", "Action", "ResetButton"}
_EXPRESSIONS = {
    "True", "False", "EqIdVal", "EqIdValList", "EqIdId", "And", "Or", "Not", "Equal",
    "GreaterThan", "LessThan", "GreaterEqual", "LessEqual", "BitWiseAnd", "BitWiseOr",
    "BitWiseNot", "Value", "Security", "QuestionRef1", "QuestionRef2", "StringId", "Uint8",
    "Uint16", "Uint32", "Uint64", "Dup", "Match",
}
_UI = _QUESTIONS | {"Ref", "Subtitle", "Text"}
_INT = r"-?(?:0x[0-9A-Fa-f]+|\d+)"


def _parse_int(value: str | None):
    if value is None:
        return None
    try:
        return int(value, 0)
    except (ValueError, TypeError):
        return None


def _regex_int(text: str, name: str):
    m = re.search(rf"\b{re.escape(name)}:\s*({_INT})", text)
    return _parse_int(m.group(1)) if m else None


def _regex_hex(text: str, name: str):
    """Return normalized 0x... text for IDs/offsets while keeping numeric fields numeric."""
    value = _regex_int(text, name)
    return None if value is None else hex(value)


def _quoted_fields(opcode: str, raw: str, style: str = "question") -> tuple[str, str, str]:
    """Return (prompt/title, help, tail) for a logical opcode line.

    IFRExtractor prints firmware strings verbatim: some Help strings contain
    embedded newlines and unescaped double quotes. The field separator belonging
    to the tail is therefore found from the right, not with a naive quoted regex.
    """
    rest = raw[len(opcode):].lstrip()
    if rest.startswith("Prompt: \""):
        begin = len("Prompt: \"")
    elif rest.startswith("Option: \""):
        begin = len("Option: \"")
    else:
        return "", "", rest
    sep = rest.find("\", Help: \"", begin)
    if sep < 0:
        # Text/Subtitle and a few malformed firmware strings may omit Help.
        sep2 = rest.find("\", ", begin)
        if sep2 < 0:
            return rest[begin:].rstrip('"'), "", ""
        return rest[begin:sep2], "", rest[sep2 + 3:]
    first = rest[begin:sep]
    after_help = sep + len("\", Help: \"")
    if style == "subtitle":
        markers = ["\", Flags:"]
    elif opcode == "Text":
        markers = ["\", Text: \"", "\", Flags:", "\", QuestionFlags:"]
    elif opcode == "Option":
        markers = ["\", Value:"]
    else:
        markers = ["\", QuestionFlags:", "\", QuestionConfig:", "\", Flags:", "\", Text: \""]
    choices = []
    for marker in markers:
        pos = rest.find(marker, after_help)
        if pos >= 0:
            choices.append((pos, marker))
    if not choices:
        end = rest.rfind("\"")
        if end < after_help:
            end = len(rest)
        return first, rest[after_help:end], ""
    pos, marker = min(choices)
    return first, rest[after_help:pos], rest[pos + len(marker):].lstrip()


def _logical_opcodes(text: str):
    """Join physical continuation lines into logical IFR opcode records."""
    current = None
    for physical_no, raw in enumerate(text.splitlines(), 1):
        if raw.startswith("Program version:") or raw.startswith("Extracting "):
            continue
        if raw.startswith("FormSet Guid:"):
            if current:
                yield current
            current = {"line": physical_no, "indent": 0, "opcode": "FormSet", "raw": raw.strip()}
            continue
        leading_tabs = len(raw) - len(raw.lstrip("\t"))
        stripped = raw.lstrip("\t ")
        m = re.match(r"([A-Za-z][A-Za-z0-9]*)\b", stripped)
        is_opcode = bool(leading_tabs and m and m.group(1) in _OPCODES)
        if is_opcode:
            if current:
                yield current
            current = {"line": physical_no, "indent": leading_tabs, "opcode": m.group(1), "raw": stripped}
        elif current is not None:
            # Continuation of Help/Prompt text; preserve original line content.
            current["raw"] += "\n" + raw
    if current:
        yield current


def _condition_record(frame: dict) -> dict:
    return {"kind": frame.get("kindName", "Condition"), "expression": list(frame["expression"])}


def _flags_for(stack: list[dict]) -> list[dict]:
    return [_condition_record(f) for f in stack if f["kind"] == "cond"]


def parse_ifr_text(text: str) -> list[dict]:
    formsets: list[dict] = []
    current_fs: dict | None = None
    forms: list[dict] = []
    frames: list[dict] = []

    def new_formset(header: str):
        nonlocal current_fs, forms, frames
        m = re.match(r"FormSet Guid:\s*([0-9A-Fa-f-]+),\s*Title:\s*\"(.*?)\",\s*Help:\s*\"(.*)\"\s*$", header)
        if not m:
            guid = re.search(r"FormSet Guid:\s*([0-9A-Fa-f-]+)", header)
            current_fs = {"guid": guid.group(1).upper() if guid else "", "title": "", "help": "", "forms": [],
                          "varStores": []}
        else:
            current_fs = {"guid": m.group(1).upper(), "title": m.group(2), "help": m.group(3), "forms": [],
                          "varStores": []}
        forms = current_fs["forms"]
        formsets.append(current_fs)
        frames = []

    for tok in _logical_opcodes(text):
        op, raw, indent, line = tok["opcode"], tok["raw"], tok["indent"], tok["line"]
        if op == "FormSet":
            new_formset(raw)
            continue
        if current_fs is None:
            continue
        if op == "Form":
            # A new Form at the same indentation always follows a completed form.
            frames = []
            m = re.match(r"Form\s+FormId:\s*([^,]+),\s*Title:\s*\"(.*)\"\s*$", raw, re.S)
            if not m:
                continue
            fid = _parse_int(m.group(1).strip())
            form = {"formId": hex(fid) if fid is not None else m.group(1).strip(), "formIdInt": fid,
                    "title": m.group(2), "sourceLine": line, "items": []}
            forms.append(form)
            frames.append({"kind": "form", "indent": indent, "form": form})
            continue
        if op == "VarStore" or op == "VarStoreEfi":
            m = re.match(r"VarStore(?:Efi)?\s+Guid:\s*([^,]+),\s+VarStoreId:\s*([^,]+),\s*(?:Attributes:\s*[^,]+,\s*)?Size:\s*([^,]+),\s*Name:\s*\"(.*)\"", raw, re.S)
            if m:
                current_fs["varStores"].append({"guid": m.group(1).strip().upper(), "id": _regex_hex(raw, "VarStoreId"),
                                                "size": _regex_int(raw, "Size"), "name": m.group(4), "efi": op == "VarStoreEfi"})
            continue
        if op == "End":
            # End belongs to the deepest opener at this indentation or deeper.
            # Ref blocks without frames (optional Image) simply match nothing.
            while frames and frames[-1]["indent"] >= indent:
                frames.pop()
            continue
        if not frames:
            continue
        top = frames[-1]
        # ---- content of a question block: options/defaults (possibly conditioned) ----
        question_frame = next((f for f in reversed(frames) if f["kind"] == "question"), None)
        if question_frame is not None:
            q = question_frame["item"]
            if op == "OneOfOption" or op == "DateOption" or op == "TimeOption":
                m = re.match(r"OneOfOption\s+Option:\s*\"(.*?)\"\s+Value:\s*(" + _INT + r")(.*)$", raw, re.S)
                if not m:
                    m = re.match(r"OneOfOption\s+Option:\s*\"(.*)\"\s+Value:\s*(" + _INT + r")(.*)$", raw, re.S)
                if m:
                    q["options"].append({
                        "label": m.group(1), "value": _parse_int(m.group(2)),
                        "isDefault": "Default" in [x.strip() for x in m.group(3).split(",")],
                        "isManufacturingDefault": "MfgDefault" in [x.strip() for x in m.group(3).split(",")],
                        "conditions": _flags_for(frames[frames.index(question_frame) + 1:]),
                    })
                continue
            if op == "Default":
                default_id = _regex_int(raw, "DefaultId")
                if default_id in (None, 0):
                    q["_defaults"].append({
                        "defaultId": default_id, "value": _regex_int(raw, "Value"), "string": _regex_string(raw, "String")
                    })
                continue
            # Nested SuppressIf around OneOfOption is tracked for option conditions.
            if op in _CONDITIONALS:
                frames.append({"kind": "cond", "indent": indent, "kindName": op, "expression": []})
                continue
            if op in _EXPRESSIONS:
                # Attach expression to nearest condition frame inside the question.
                for f in reversed(frames):
                    if f["kind"] == "question":
                        break
                    if f["kind"] == "cond":
                        f["expression"].append(raw.strip())
                        break
                continue
            # An unexpected other item inside a question: ignore rather than corrupt parent form.
            continue
        # ---- inside a Form or a conditional block ----
        if op in _CONDITIONALS:
            frames.append({"kind": "cond", "indent": indent, "kindName": op, "expression": []})
            continue
        if op in _EXPRESSIONS:
            for f in reversed(frames):
                if f["kind"] == "cond":
                    f["expression"].append(raw.strip())
                    break
            continue
        if op not in _UI:
            continue
        form = next((f["form"] for f in reversed(frames) if f["kind"] == "form"), None)
        if form is None:
            continue
        conditions = _flags_for(frames)
        if op == "Ref":
            prompt, help_text, tail = _quoted_fields(op, raw)
            target = _regex_int(tail, "FormId")
            item = {"kind": "Ref", "prompt": prompt, "help": help_text, "sourceLine": line,
                    "targetFormId": hex(target) if target is not None else "", "targetFormIdInt": target,
                    "conditions": conditions}
            form["items"].append(item)
            continue
        if op == "Subtitle":
            prompt, help_text, tail = _quoted_fields(op, raw, "subtitle")
            item = {"kind": "Subtitle", "prompt": prompt, "help": help_text, "sourceLine": line, "conditions": conditions}
            form["items"].append(item)
            # Subtitle blocks are closed by End in the extractor output.
            frames.append({"kind": "subtitle", "indent": indent})
            continue
        if op == "Text":
            prompt, help_text, tail = _quoted_fields(op, raw)
            m = re.search(r'\bText:\s*"(.*)"\s*$', raw, re.S)
            item = {"kind": "Text", "prompt": prompt, "help": help_text, "text": m.group(1) if m else "",
                    "sourceLine": line, "conditions": conditions}
            form["items"].append(item)
            continue
        prompt, help_text, tail = _quoted_fields(op, raw)
        item = {"kind": op, "prompt": prompt, "help": help_text, "sourceLine": line, "conditions": conditions,
                "questionId": _regex_hex(tail, "QuestionId"), "questionFlags": _regex_hex(tail, "QuestionFlags"),
                "varStoreId": _regex_hex(tail, "VarStoreId"), "varOffset": _regex_hex(tail, "VarOffset"),
                "varStoreInfo": _regex_hex(tail, "VarStoreInfo"), "flags": _regex_hex(tail, "Flags"),
                "size": _regex_int(tail, "Size"), "min": _regex_int(tail, "Min"), "max": _regex_int(tail, "Max"),
                "step": _regex_int(tail, "Step"), "minSize": _regex_int(tail, "MinSize"),
                "maxSize": _regex_int(tail, "MaxSize"), "options": [], "_defaults": []}
        m = re.search(r"\bDefault:\s*(Enabled|Disabled)", tail)
        if m:
            item["checkboxDefault"] = m.group(1) == "Enabled"
        m = re.search(r"\bMfgDefault:\s*(Enabled|Disabled)", tail)
        if m:
            item["checkboxMfgDefault"] = m.group(1) == "Enabled"
        m = re.search(r"\bQuestionConfig:\s*\"(.*)\"", tail, re.S)
        if m:
            item["questionConfig"] = m.group(1)
        form["items"].append(item)
        if op in _QUESTIONS:
            frames.append({"kind": "question", "indent": indent, "item": item})
        continue

    # Finalize defaults and Resolve references / canonical paths.
    for fs in formsets:
        _finalize_formset(fs)
    return formsets


def _regex_string(text: str, name: str):
    m = re.search(rf'\b{re.escape(name)}:\s*"(.*?)"', text, re.S)
    return m.group(1) if m else None


def _finalize_formset(fs: dict) -> None:
    forms = fs["forms"]
    by_id = {}
    for idx, form in enumerate(forms):
        fid = form.get("formIdInt")
        if fid is not None:
            by_id.setdefault(fid, form)
        form["index"] = idx
    for form in forms:
        form["pathFormIds"] = []
        form["pathTitles"] = []
        form["reachable"] = False
        form["submenuCount"] = sum(1 for x in form["items"] if x["kind"] == "Ref" and x.get("targetFormIdInt") in by_id)
        form["questionCount"] = sum(1 for x in form["items"] if x["kind"] in _QUESTIONS)
        form["visibleItemCount"] = sum(1 for x in form["items"] if not any(c["kind"] == "SuppressIf" for c in x.get("conditions", [])))
        for item in form["items"]:
            if item["kind"] == "Ref":
                target_int = item.get("targetFormIdInt")
                target = by_id.get(target_int)
                item["targetFound"] = target is not None
                item["targetTitle"] = target["title"] if target is not None else ""
            elif item["kind"] == "Subtitle":
                item.pop("_defaults", None)
            if item["kind"] in _QUESTIONS:
                _finalize_question(item)
            # Avoid C# having to care about Python-only helper keys.
            item.pop("_defaults", None)
    if not forms:
        return
    root = forms[0]
    root["reachable"] = True
    root["pathFormIds"] = [root["formId"]]
    root["pathTitles"] = [root["title"] or fs.get("title") or "BIOS Setup"]
    q = deque([root])
    seen = {id(root)}
    while q:
        cur = q.popleft()
        for item in cur["items"]:
            if item["kind"] != "Ref":
                continue
            target = by_id.get(item.get("targetFormIdInt"))
            if target is None or id(target) in seen:
                continue
            seen.add(id(target))
            target["reachable"] = True
            target["pathFormIds"] = cur["pathFormIds"] + [target["formId"]]
            target["pathTitles"] = cur["pathTitles"] + [target["title"] or item["prompt"] or "子菜单"]
            q.append(target)
    # Keep orphan forms accessible with their own title rather than hiding data.
    for form in forms:
        if not form["reachable"]:
            form["pathFormIds"] = [form["formId"]]
            form["pathTitles"] = [form["title"] or "（未引用表单）"]
    fs["rootFormId"] = root["formId"]
    fs["forms"] = forms
    fs["stats"] = _stats(fs)


def _finalize_question(item: dict) -> None:
    defaults = item.get("_defaults", [])
    kind = item["kind"]
    options = item.get("options", [])
    default_value = None
    default_label = None
    if kind in ("OneOf", "OrderedList"):
        chosen = next((o for o in options if o.get("isDefault")), None)
        if chosen is not None:
            default_value = chosen["value"]
            default_label = chosen["label"]
    elif kind == "CheckBox":
        if "checkboxDefault" in item:
            default_value = 1 if item["checkboxDefault"] else 0
            default_label = "Enabled" if item["checkboxDefault"] else "Disabled"
    elif kind == "Numeric":
        d = next((x for x in defaults if x.get("value") is not None), None)
        if d is not None:
            default_value = d["value"]
            default_label = str(d["value"])
    elif kind == "String":
        d = next((x for x in defaults if x.get("string") is not None), None)
        if d is not None:
            default_label = d["string"]
    item["defaultValue"] = default_value
    item["defaultLabel"] = default_label
    item["isInteractiveQuestion"] = kind in ("OneOf", "CheckBox", "Numeric", "OrderedList")
    item["optionCount"] = len(options)


def _stats(fs: dict) -> dict:
    forms = fs["forms"]
    by_kind: dict[str, int] = {}
    options = 0
    conditional_items = 0
    for form in forms:
        for item in form["items"]:
            by_kind[item["kind"]] = by_kind.get(item["kind"], 0) + 1
            options += len(item.get("options", []))
            if item.get("conditions"):
                conditional_items += 1
    return {"forms": len(forms), "reachableForms": sum(1 for f in forms if f["reachable"]),
            "itemsByKind": by_kind, "questions": sum(v for k, v in by_kind.items() if k in _QUESTIONS),
            "options": options, "conditionalItems": conditional_items,
            "submenus": by_kind.get("Ref", 0)}
