   // NOT RETAIL (Amber Classic practice tool): a clickable panel over the chat. It appears once the server greets the seat with a line
   // holding "[Practice]"; each button sends one chat command as the chat's Enter key does (ChatSend), opening the entry first when it is closed.
   static var practiceRoot;
   static var practiceShown = false;
   static var practiceOpen = false;
   static var practiceGridOpen = false;
   static var practiceMode = "me";
   static var practiceSpellSlot = 0;
   static var practiceSpells = ["Flash","Ignite","Heal","Ghost","Exhaust","Smite","Cleanse","Clairvoyance","Clarity","Teleport","Revive","Surge","Promote"];
   static var practicePending = null;
   static var practicePendingAt = 0;
   static var practiceChampions = ["Ahri","Akali","Alistar","Amumu","Anivia","Annie","Ashe","Blitzcrank","Brand","Caitlyn","Cassiopeia","Chogath","Corki","DrMundo","Evelynn","Ezreal","FiddleSticks","Fizz","Galio","Gangplank","Garen","Gragas","Graves","Heimerdinger","Irelia","Janna","JarvanIV","Jax","Karma","Karthus","Kassadin","Katarina","Kayle","Kennen","KogMaw","Leblanc","LeeSin","Leona","Lux","Malphite","Malzahar","Maokai","MasterYi","MissFortune","MonkeyKing","Mordekaiser","Morgana","Nasus","Nidalee","Nocturne","Nunu","Olaf","Orianna","Pantheon","Poppy","Rammus","Renekton","Riven","Rumble","Ryze","Sejuani","Shaco","Shen","Shyvana","Singed","Sion","Sivir","Skarner","Sona","Soraka","Swain","Talon","Taric","Teemo","Tristana","Trundle","Tryndamere","TwistedFate","Twitch","Udyr","Urgot","Vayne","Veigar","Viktor","Vladimir","Volibear","Warwick","Xerath","XinZhao","Yorick","Zilean"];
   static function practiceInit()
   {
      var root = _root.createEmptyMovieClip("amberPractice",_root.getNextHighestDepth());
      Riot.Hud.Main.practiceRoot = root;
      root._visible = false;
      root.onEnterFrame = function()
      {
         Riot.Hud.Main.practiceFrame();
      };
   }
   static function practiceHeard(value)
   {
      if(!Riot.Hud.Main.practiceShown && value != null && String(value).indexOf("[Practice]") >= 0)
      {
         Riot.Hud.Main.practiceShown = true;
         Riot.Hud.Main.practiceBuild();
      }
   }
   static function practiceEntryOpen()
   {
      var box = Riot.Hud.Main.hud.chatBox;
      return box != null && box.txInputChat != null && box.txInputChat.visible == true;
   }
   static function practiceSend(cmd)
   {
      // ChatSend is the chat's Enter key: with the entry closed it only opens it, with the entry open it sends the text it is given and
      // closes the entry. So a closed entry is opened first and the command sent once the game has opened it (practiceFrame).
      if(Riot.Hud.Main.practiceEntryOpen())
      {
         Riot.Hud.Main.practiceSendNow(cmd);
         return undefined;
      }
      Riot.Hud.Main.practicePending = cmd;
      Riot.Hud.Main.practicePendingAt = getTimer();
      fscommand("ChatSend","");
   }
   static function practiceSendNow(cmd)
   {
      Riot.Hud.Main.hud.chatBox.txInputChat._textField.text = cmd;
      fscommand("ChatSend",cmd);
   }
   static function practiceFrame()
   {
      var root = Riot.Hud.Main.practiceRoot;
      if(root == null || !Riot.Hud.Main.practiceShown)
      {
         return undefined;
      }
      if(Riot.Hud.Main.practicePending != null)
      {
         if(Riot.Hud.Main.practiceEntryOpen())
         {
            var pending = Riot.Hud.Main.practicePending;
            Riot.Hud.Main.practicePending = null;
            Riot.Hud.Main.practiceSendNow(pending);
         }
         else if(getTimer() - Riot.Hud.Main.practicePendingAt > 1500)
         {
            Riot.Hud.Main.practicePending = null;
         }
      }
      var anchor = Riot.Hud.Main.hud.chatBox.chatBkgMessage.graphics;
      if(anchor != null)
      {
         var p = {x:0,y:0};
         anchor.localToGlobal(p);
         _root.globalToLocal(p);
         root._x = p.x;
         root._y = p.y;
      }
   }
   static function practiceFont()
   {
      var f = Riot.Hud.Main.hud.chatBox.fontFace;
      return f == null ? Riot.Hud.Main.localFont : f;
   }
   static function practiceBox(clip, w, h, fill, alpha, line)
   {
      clip.clear();
      clip.lineStyle(1,line,100);
      clip.beginFill(fill,alpha);
      clip.moveTo(0,0);
      clip.lineTo(w,0);
      clip.lineTo(w,h);
      clip.lineTo(0,h);
      clip.lineTo(0,0);
      clip.endFill();
   }
   static function practiceText(clip, name, text, x, y, w, h, size, color, align)
   {
      var tf = clip.createTextField(name,clip.getNextHighestDepth(),x,y,w,h);
      tf.embedFonts = true;
      tf.selectable = false;
      tf.antiAliasType = "advanced";
      tf.text = text;
      var fmt = new TextFormat();
      fmt.font = Riot.Hud.Main.practiceFont();
      fmt.size = size;
      fmt.color = color;
      fmt.align = align;
      tf.setTextFormat(fmt);
      return tf;
   }
   static function practiceButton(parent, label, x, y, w, cmd)
   {
      var b = parent.createEmptyMovieClip("b" + parent.getNextHighestDepth(),parent.getNextHighestDepth());
      b._x = x;
      b._y = y;
      b.w = w;
      b.cmd = cmd;
      Riot.Hud.Main.practiceBox(b,w,18,1381653,90,13150830);
      Riot.Hud.Main.practiceText(b,"t",label,0,1,w,18,11,15790320,"center");
      b.onRollOver = function()
      {
         Riot.Hud.Main.practiceBox(this,this.w,18,3297363,95,16766720);
      };
      b.onRollOut = b.onReleaseOutside = function()
      {
         Riot.Hud.Main.practiceBox(this,this.w,18,1381653,90,13150830);
      };
      b.onRelease = function()
      {
         Riot.Hud.Main.practiceClick(this.cmd);
      };
      return b;
   }
   static function practiceClick(cmd)
   {
      if(cmd == "#toggle")
      {
         Riot.Hud.Main.practiceOpen = !Riot.Hud.Main.practiceOpen;
         Riot.Hud.Main.practiceGridOpen = false;
         Riot.Hud.Main.practiceSpellSlot = 0;
         Riot.Hud.Main.practiceBuild();
         return undefined;
      }
      if(cmd == "#grid")
      {
         Riot.Hud.Main.practiceGridOpen = !Riot.Hud.Main.practiceGridOpen;
         Riot.Hud.Main.practiceSpellSlot = 0;
         Riot.Hud.Main.practiceBuild();
         return undefined;
      }
      if(cmd.indexOf("#spells:") == 0)
      {
         var slot = Number(cmd.substring(8));
         Riot.Hud.Main.practiceSpellSlot = Riot.Hud.Main.practiceSpellSlot == slot ? 0 : slot;
         Riot.Hud.Main.practiceGridOpen = false;
         Riot.Hud.Main.practiceBuild();
         return undefined;
      }
      if(cmd.indexOf("#spell:") == 0)
      {
         Riot.Hud.Main.practiceSend("/summoner " + Riot.Hud.Main.practiceSpellSlot + " " + cmd.substring(7));
         return undefined;
      }
      if(cmd.indexOf("#mode:") == 0)
      {
         Riot.Hud.Main.practiceMode = cmd.substring(6);
         Riot.Hud.Main.practiceBuild();
         return undefined;
      }
      if(cmd.indexOf("#champ:") == 0)
      {
         var name = cmd.substring(7);
         var mode = Riot.Hud.Main.practiceMode;
         Riot.Hud.Main.practiceSend(mode == "me" ? "/champ " + name : "/dummy " + mode + " " + name);
         return undefined;
      }
      Riot.Hud.Main.practiceSend(cmd);
   }
   static function practiceRow(panel, y, label, buttons)
   {
      Riot.Hud.Main.practiceText(panel,"l" + y,label,6,y + 1,70,18,11,13150830,"left");
      var x = 76;
      var i = 0;
      while(i < buttons.length)
      {
         var w = buttons[i][2] != null ? buttons[i][2] : 54;
         Riot.Hud.Main.practiceButton(panel,buttons[i][0],x,y,w,buttons[i][1]);
         x += w + 4;
         i++;
      }
   }
   static function practiceBuild()
   {
      var root = Riot.Hud.Main.practiceRoot;
      if(root == null)
      {
         return undefined;
      }
      root.panel.removeMovieClip();
      root.toggle.removeMovieClip();
      root._visible = Riot.Hud.Main.practiceShown;
      var toggle = root.createEmptyMovieClip("toggle",1);
      Riot.Hud.Main.practiceButton(toggle,Riot.Hud.Main.practiceOpen ? "Practice  x" : "Practice",0,-24,90,"#toggle");
      if(!Riot.Hud.Main.practiceOpen)
      {
         return undefined;
      }
      var rows = [
         ["Waves",[["On","/waves on"],["Off","/waves off"],["Now","/wave"],["Clear","/clear minions"]]],
         ["Map",[["Camps","/camps"],["Turrets on","/turrets on",70],["Turrets off","/turrets off",70],["Vision on","/vision on",62],["Vision off","/vision off",62]]],
         ["Dummy",[["Enemy","/dummy enemy"],["Ally","/dummy ally"],["Choose...","#grid",64],["Revive","/dummy revive on"],["Clear","/dummy clear"]]],
         ["Dummy acts",[["Attack","/dummy attack on"],["No attack","/dummy attack off",64],["Walk","/dummy move on"],["Stand","/dummy move off"]]],
         ["Dummy level",[["1","/dummy level 1",30],["6","/dummy level 6",30],["11","/dummy level 11",30],["18","/dummy level 18",30],["HP 1000","/dummy hp 1000",60],["HP 3000","/dummy hp 3000",60],["Armor 100","/dummy armor 100",70]]],
         ["Dummy resist",[["Armor 0","/dummy armor 0",60],["Armor 200","/dummy armor 200",70],["MR 0","/dummy mr 0",50],["MR 100","/dummy mr 100",56],["MR 200","/dummy mr 200",56]]],
         ["Me",[["Heal","/heal"],["HP 50%","/hp 50"],["HP 10%","/hp 10"],["Revive","/revive"],["Champion...","#grid",76]]],
         ["Summoners",[["D...","#spells:1",50],["F...","#spells:2",50]]],
         ["Level",[["+1","/level",30],["6","/level 6",30],["11","/level 11",30],["18","/level 18",30],["Gold +5k","/gold 5000",62],["Skills reset","/skills reset",80]]],
         ["Toggles",[["No CD","/cooldowns on"],["CD","/cooldowns off",40],["Mana","/mana on"],["No mana","/mana off",62],["God","/god on",44],["No god","/god off",54]]],
         ["Move",[["TP ping","/tp"],["Base","/tp base"],["Speed 1","/speed 1"],["Speed 2","/speed 2"],["Speed 4","/speed 4"]]],
         ["Damage",[["5 s","/damage 5",40],["10 s","/damage 10",40],["30 s","/damage 30",40],["Reset","/damage reset"],["Help","/help"]]]
      ];
      var height = 8 + rows.length * 22;
      var panel = root.createEmptyMovieClip("panel",2);
      panel._y = -30 - height;
      Riot.Hud.Main.practiceBox(panel,470,height,0,80,13150830);
      var i = 0;
      while(i < rows.length)
      {
         Riot.Hud.Main.practiceRow(panel,6 + i * 22,rows[i][0],rows[i][1]);
         i++;
      }
      if(Riot.Hud.Main.practiceGridOpen)
      {
         Riot.Hud.Main.practiceGrid(panel);
      }
      if(Riot.Hud.Main.practiceSpellSlot > 0)
      {
         Riot.Hud.Main.practiceSpellGrid(panel);
      }
   }
   static function practiceSpellGrid(panel)
   {
      var names = Riot.Hud.Main.practiceSpells;
      var columns = 4;
      var lines = Math.ceil(names.length / columns);
      var height = 34 + lines * 20;
      var grid = panel.createEmptyMovieClip("spells",panel.getNextHighestDepth());
      grid._x = 480;
      grid._y = panel._height - height;
      Riot.Hud.Main.practiceBox(grid,columns * 92 + 8,height,0,85,13150830);
      Riot.Hud.Main.practiceText(grid,"h","Summoner spell " + (Riot.Hud.Main.practiceSpellSlot == 1 ? "D" : "F"),6,7,200,18,11,13150830,"left");
      Riot.Hud.Main.practiceButton(grid,"Close",columns * 92 - 58,6,60,"#spells:" + Riot.Hud.Main.practiceSpellSlot);
      var i = 0;
      while(i < names.length)
      {
         Riot.Hud.Main.practiceButton(grid,names[i],6 + (i % columns) * 92,30 + Math.floor(i / columns) * 20,90,"#spell:" + names[i]);
         i++;
      }
   }
   static function practiceGrid(panel)
   {
      var names = Riot.Hud.Main.practiceChampions;
      var columns = 7;
      var lines = Math.ceil(names.length / columns);
      var height = 34 + lines * 20;
      var grid = panel.createEmptyMovieClip("grid",panel.getNextHighestDepth());
      grid._x = 480;
      grid._y = panel._height - height;
      Riot.Hud.Main.practiceBox(grid,7 * 82 + 8,height,0,85,13150830);
      var mode = Riot.Hud.Main.practiceMode;
      Riot.Hud.Main.practiceButton(grid,(mode == "me" ? "> " : "") + "My champion",6,6,110,"#mode:me");
      Riot.Hud.Main.practiceButton(grid,(mode == "enemy" ? "> " : "") + "Enemy dummy",120,6,110,"#mode:enemy");
      Riot.Hud.Main.practiceButton(grid,(mode == "ally" ? "> " : "") + "Ally dummy",234,6,110,"#mode:ally");
      Riot.Hud.Main.practiceButton(grid,"Close",348,6,60,"#grid");
      var i = 0;
      while(i < names.length)
      {
         Riot.Hud.Main.practiceButton(grid,names[i],6 + (i % columns) * 82,30 + Math.floor(i / columns) * 20,80,"#champ:" + names[i]);
         i++;
      }
   }
