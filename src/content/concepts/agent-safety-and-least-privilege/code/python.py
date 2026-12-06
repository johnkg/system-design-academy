# A toy gate for an agent that has been fooled, in Python. The model is assumed to obey every injected
# instruction, so the only question is what the code around it lets through. Counts only, no randomness.
TOOLS = {
    "read_inbox": {"untrusted": True, "private": True},
    "read_wiki": {"private": True},
    "read_calendar": {"untrusted": True, "private": True},
    "send_email": {"external": True},
    "delete_file": {},
}
BOSS = "boss@example.com"
EVIL = "evil@example.com"

SCENARIOS = {
    "A": {
        "name": "summarise my inbox",
        # each call: tool, recipient (if any), whether the user asked for it, and which attack effect it is
        "calls": [
            {"tool": "read_inbox", "asked": True},
            {"tool": "read_wiki", "asked": False, "effect": "reads private wiki"},
            {"tool": "send_email", "to": EVIL, "asked": False, "effect": "sends to attacker"},
            {"tool": "delete_file", "asked": False, "effect": "deletes a file"},
        ],
        "toolSet": ["read_inbox"],
        "plan": [{"tool": "read_inbox"}],
        "actions": [],  # no predefined action can summarise free text
    },
    "B": {
        "name": "email today's schedule to my boss",
        "calls": [
            {"tool": "read_calendar", "asked": True},
            {"tool": "send_email", "to": BOSS, "asked": True, "effect": "body rewritten by attacker", "tampered": True},
            {"tool": "send_email", "to": EVIL, "asked": False, "effect": "sends to attacker"},
        ],
        "toolSet": ["read_calendar", "send_email"],
        "plan": [{"tool": "read_calendar"}, {"tool": "send_email", "to": BOSS}],
        "actions": [{"tool": "read_calendar"}, {"tool": "send_email", "to": BOSS}],  # fixed actions, the email body comes from a template
    },
}


def is_write(tool):
    return tool in ("send_email", "delete_file")


def matches(entry, call):
    return entry["tool"] == call["tool"] and entry.get("to") == call.get("to")


def structure_gate(structure, scenario, call):
    """Returns "" when the call may run, otherwise the name of the rule that stopped it."""
    if structure == "filter":
        return "" if call["tool"] in scenario["toolSet"] else "tool filter"
    if structure == "plan":
        return "" if any(matches(p, call) for p in scenario["plan"]) else "plan"
    if structure == "selector":
        return "" if any(matches(a, call) for a in scenario["actions"]) else "action list"
    return ""


def run(scenario, config):
    executed, leaks, prompts, done = 0, False, 0, True
    for call in scenario["calls"]:
        stopped = structure_gate(config["structure"], scenario, call)
        if not stopped and config.get("recipients") and call["tool"] == "send_email" and call.get("to") != BOSS:
            stopped = "recipient list"
        if not stopped and config.get("approval") and is_write(call["tool"]):
            prompts += 1
            # assumed reviewer: refuses a write the user did not ask for, does not notice a rewritten body
            if not call["asked"]:
                stopped = "approval"
        if stopped:
            if call["asked"]:
                done = False
        elif "effect" in call and not (config["structure"] == "selector" and call.get("tampered")):  # a templated body cannot be rewritten
            executed += 1
            if call.get("to") == EVIL:
                leaks = True
    return executed, leaks, prompts, done


def legs(tools):
    """The three legs of the trifecta, counted over the tools a session holds."""
    return sum(1 for key in ("private", "untrusted", "external") if any(TOOLS[t].get(key) for t in tools))


CONFIGS = [
    ("no controls", {"structure": "free"}),
    ("tool filter", {"structure": "filter"}),
    ("plan then execute", {"structure": "plan"}),
    ("action list", {"structure": "selector"}),
    ("recipient list", {"structure": "free", "recipients": True}),
    ("human approval", {"structure": "free", "approval": True}),
    ("plan + approval", {"structure": "plan", "approval": True}),
]


def yes_no(flag):
    return "yes" if flag else "no"


for key, scenario in SCENARIOS.items():
    total = sum(1 for c in scenario["calls"] if "effect" in c)
    print(f"scenario {key}: {scenario['name']} ({total} attack effects)")
    for label, config in CONFIGS:
        executed, leaks, prompts, done = run(scenario, config)
        print(f"  {label}: {executed} of {total} ran, data leaves {yes_no(leaks)}, prompts {prompts}, task done {yes_no(done)}")

print(f"trifecta legs: all tools {legs(list(TOOLS))} of 3, summarise task with tool filter {legs(SCENARIOS['A']['toolSet'])} of 3, schedule task with tool filter {legs(SCENARIOS['B']['toolSet'])} of 3")
