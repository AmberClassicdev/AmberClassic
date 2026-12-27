"""python3 build.py <ffdec.jar> <HudChat.gfx du client> <sortie.gfx> : ajoute AugmentPanel.as au film du chat du client 1.0.0.150.
Rien du client n'est gardé dans le dépôt ; la sortie se pose dans DATA/Menu d'une COPIE du client."""
import pathlib, shutil, subprocess, sys, tempfile

jar, stock, out = sys.argv[1:4]
here = pathlib.Path(__file__).parent
def ffdec(*args): subprocess.run(["java", "-Djava.awt.headless=true", "-jar", jar, *map(str, args)], check=True, stdout=subprocess.DEVNULL)
def once(text, old, new):
    assert text.count(old) == 1, (old, text.count(old))
    return text.replace(old, new)
with tempfile.TemporaryDirectory() as tmp:
    tmp = pathlib.Path(tmp)
    ffdec("-export", "script", tmp / "all", stock)
    main, parser = "__Packages/Riot/Hud/Main.as", "__Packages/Riot/Hud/Communication/CommandParser.as"
    text = {n: (tmp / "all/scripts" / n).read_text("utf-8").replace("\r\n", "\n") for n in (main, parser)}
    text[main] = once(text[main], "      _loc2_.addChild(Riot.Hud.Main.hud);\n", "      _loc2_.addChild(Riot.Hud.Main.hud);\n      Riot.Hud.Main.tdInit();\n")
    text[main] = text[main].rstrip()[:-1] + (here / "AugmentPanel.as").read_text("utf-8") + "}\n"
    head = "   static function Add_Message(value)\n   {\n"
    text[parser] = once(text[parser], head, head + "      if(Riot.Hud.Main.tdHeard(value))\n      {\n         return undefined;\n      }\n")
    for call, typing in (("Open", "true"), ("Close", "false")):
        head = "   static function Text_Entry_%s(value)\n   {\n" % call
        text[parser] = once(text[parser], head, head + "      Riot.Hud.Main.tdTyping = %s;\n" % typing)
    for name, body in text.items():
        target = tmp / "mine/scripts" / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(body, "utf-8")
    ffdec("-importScript", stock, tmp / "new.gfx", tmp / "mine")
    shutil.copyfile(tmp / "new.gfx", out)
print(out, pathlib.Path(out).stat().st_size)
