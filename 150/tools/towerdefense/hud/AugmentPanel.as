   // Personal tower defense mode: three cards in the middle of the screen, built from chat lines that hold "[TDA]" and never shown in
   // the chat. Lines: "open|title", "card|slot|tier|icon|name", "text|slot|description", "button|slot|label" (one, under the
   // cards), "show", "close". A click sends "!td pick <slot>".
   // The bar at the top: "bar|wave|lives|next|seconds|button" (seconds -1: no countdown), "bar" alone takes it away. It counts down by
   // itself, and its button sends "!wave".
   // The tip beside the mouse: "tip|title|right", "tiptext|text" (several, one after the other; "^" starts a new line), "tipshow"; "tip"
   // alone takes it away. After "tipon" the movie sends where the mouse is, "!td at <x> <y> <aspect>" in thousandths of the screen, when it comes to
   // rest and, while a tip is shown, as it moves; "!td at" alone when it is on nothing of the map. The server finds the tower.
   static var tdRoot;
   static var tdCards = [];
   static var tdTitle = "";
   static var tdButton = null;
   static var tdOpen = false;
   static var tdBar;
   static var tdBarEnd = -1;
   static var tdBarNext = "";
   static var tdTip;
   static var tdTipNew = null;
   static var tdTipOn = false;
   static var tdMouseX = -1;
   static var tdMouseY = -1;
   static var tdMouseMoved = 0;
   static var tdMouseSent = "";
   static var tdMouseSentAt = 0;
   static var tdTiers = [10465470,13150830,12025824];
   static function tdInit()
   {
      Riot.Hud.Main.tdRoot = _root.createEmptyMovieClip("tdAugments",_root.getNextHighestDepth());
      Riot.Hud.Main.tdRoot._visible = false;
      Riot.Hud.Main.tdRoot.onEnterFrame = function()
      {
         Riot.Hud.Main.tdPlace();
         Riot.Hud.Main.tdBarTick();
         Riot.Hud.Main.tdMouseTick();
      };
      Riot.Hud.Main.tdBarMake();
      Riot.Hud.Main.tdTip = _root.createEmptyMovieClip("tdTip",_root.getNextHighestDepth());
      Riot.Hud.Main.tdTip._visible = false;
   }
   // The mouse is on the map: not on the cards, the bar at the top, the panels at the bottom or the minimap.
   static function tdOnMap(r, x, y)
   {
      if(Riot.Hud.Main.tdOpen || x < r.x || y < r.y || x > r.x + r.width)
      {
         return false;
      }
      var up = r.y + r.height - y;
      if(up < r.height * 0.13 || (up < r.height * 0.3 && r.x + r.width - x < r.height * 0.3))
      {
         return false;
      }
      return !(Riot.Hud.Main.tdBar._visible && y < r.y + 54 && Math.abs(x - r.x - r.width / 2) < 210);
   }
   static function tdMouseTick()
   {
      var now = getTimer();
      var r = Stage.visibleRect;
      var x = _root._xmouse;
      var y = _root._ymouse;
      if(Math.abs(x - Riot.Hud.Main.tdMouseX) + Math.abs(y - Riot.Hud.Main.tdMouseY) > 1)
      {
         Riot.Hud.Main.tdMouseX = x;
         Riot.Hud.Main.tdMouseY = y;
         Riot.Hud.Main.tdMouseMoved = now;
      }
      var on = Riot.Hud.Main.tdOnMap(r,x,y);
      if(Riot.Hud.Main.tdTip._visible)
      {
         if(on)
         {
            Riot.Hud.Main.tdTipPlace(r,x,y);
         }
         else
         {
            Riot.Hud.Main.tdTip._visible = false;
         }
      }
      // A line sent while the player types could disturb the chat.
      if(!Riot.Hud.Main.tdTipOn || Riot.Hud.Main.hud.chatBox.txInputChat.visible)
      {
         return undefined;
      }
      var line = "!td at";
      if(on)
      {
         if(now - (Riot.Hud.Main.tdTip._visible ? Riot.Hud.Main.tdMouseSentAt : Riot.Hud.Main.tdMouseMoved) < 120)
         {
            return undefined;
         }
         line += " " + Math.round((x - r.x) * 1000 / r.width) + " " + Math.round((y - r.y) * 1000 / r.height) + " " + Math.round(r.width * 1000 / r.height);
      }
      if(line == Riot.Hud.Main.tdMouseSent)
      {
         return undefined;
      }
      Riot.Hud.Main.tdMouseSent = line;
      Riot.Hud.Main.tdMouseSentAt = now;
      fscommand("Press_SendAll",line);
   }
   // Below and to the right of the mouse, on the other side where the screen ends, and above the panels at the bottom, which cover it.
   static function tdTipPlace(r, x, y)
   {
      var tip = Riot.Hud.Main.tdTip;
      // The client's own texts grow with the screen; this one was drawn for 800 lines.
      var scale = Math.max(1,r.height / 800);
      var wide = tip.wide * scale;
      var high = tip.high * scale;
      tip._xscale = tip._yscale = scale * 100;
      var left = x + 18;
      if(left + wide > r.x + r.width - 4)
      {
         left = x - 10 - wide;
      }
      var top = y + 18;
      if(top + high > r.y + r.height * 0.83)
      {
         top = Math.max(r.y + 4,r.y + r.height * 0.83 - high);
      }
      tip._x = Math.round(left);
      tip._y = Math.round(top);
   }
   static function tdTipHeard(part)
   {
      var tip = Riot.Hud.Main.tdTip;
      var made = Riot.Hud.Main.tdTipNew;
      if(part[0] == "tipon")
      {
         Riot.Hud.Main.tdTipOn = true;
      }
      else if(part[0] == "tip")
      {
         if(part.length < 3)
         {
            Riot.Hud.Main.tdTipNew = null;
            tip._visible = false;
         }
         else
         {
            Riot.Hud.Main.tdTipNew = {title:part[1],right:part[2],text:""};
         }
      }
      else if(made == null)
      {
         return undefined;
      }
      else if(part[0] == "tiptext")
      {
         made.text += part[1];
      }
      else if(part[0] == "tipshow")
      {
         for(var old in tip)
         {
            if(tip[old] instanceof TextField)
            {
               tip[old].removeTextField();
            }
         }
         tip.clear();
         tip.wide = 290;
         Riot.Hud.Main.tdText(tip,made.title,10,7,190,24,15,13150830,"left");
         Riot.Hud.Main.tdText(tip,made.right,200,10,80,20,12,14211288,"right");
         var body = Riot.Hud.Main.tdText(tip,made.text.split("^").join("\n"),10,32,270,500,12,14211288,"left");
         tip.high = body.textHeight + 46;
         body._height = body.textHeight + 6;
         Riot.Hud.Main.tdBox(tip,0,0,tip.wide,tip.high,460551,92,6968125,1);
         Riot.Hud.Main.tdTipNew = null;
         var r = Stage.visibleRect;
         tip._visible = Riot.Hud.Main.tdOnMap(r,_root._xmouse,_root._ymouse);
         Riot.Hud.Main.tdTipPlace(r,_root._xmouse,_root._ymouse);
      }
   }
   static function tdBarMake()
   {
      var bar = _root.createEmptyMovieClip("tdBar",_root.getNextHighestDepth());
      Riot.Hud.Main.tdBar = bar;
      bar._visible = false;
      Riot.Hud.Main.tdBox(bar,-210,0,420,50,460551,80,6968125,1);
      bar.wave = Riot.Hud.Main.tdText(bar," ",-204,4,200,24,16,15786192,"left");
      bar.lives = Riot.Hud.Main.tdText(bar," ",4,4,200,24,16,15786192,"right");
      bar.next = Riot.Hud.Main.tdText(bar," ",-204,27,290,20,13,14211288,"left");
      var b = bar.createEmptyMovieClip("button",bar.getNextHighestDepth());
      b._x = 114;
      b._y = 26;
      b.label = Riot.Hud.Main.tdText(b," ",0,1,90,18,12,14211288,"center");
      Riot.Hud.Main.tdBarButton(b,false);
      b.onRollOver = function()
      {
         Riot.Hud.Main.tdBarButton(this,true);
      };
      b.onRollOut = b.onReleaseOutside = function()
      {
         Riot.Hud.Main.tdBarButton(this,false);
      };
      b.onRelease = function()
      {
         fscommand("Press_SendAll","!wave");
      };
   }
   static function tdBarButton(b, hot)
   {
      b.clear();
      Riot.Hud.Main.tdBox(b,0,0,90,20,hot ? 2371649 : 1053720,94,6968125,hot ? 2 : 1);
   }
   // Writes only what has changed, in the look the field was made with.
   static function tdPut(tf, text)
   {
      if(tf.text == text)
      {
         return undefined;
      }
      var fmt = tf.look;
      tf.text = text;
      tf.setTextFormat(fmt);
   }
   static function tdBarHeard(part)
   {
      var bar = Riot.Hud.Main.tdBar;
      if(part.length < 6)
      {
         bar._visible = false;
         return undefined;
      }
      Riot.Hud.Main.tdPut(bar.wave,part[1]);
      Riot.Hud.Main.tdPut(bar.lives,part[2]);
      Riot.Hud.Main.tdBarNext = part[3];
      var left = Number(part[4]);
      if(left < 0)
      {
         Riot.Hud.Main.tdBarEnd = -1;
      }
      else
      {
         // A line a second early or late does not make the count jump.
         var end = getTimer() + left * 1000;
         if(Riot.Hud.Main.tdBarEnd < 0 || Math.abs(end - Riot.Hud.Main.tdBarEnd) > 1500)
         {
            Riot.Hud.Main.tdBarEnd = end;
         }
      }
      bar.button._visible = part[5].length > 0;
      if(part[5].length > 0)
      {
         Riot.Hud.Main.tdPut(bar.button.label,part[5]);
      }
      bar._visible = true;
      Riot.Hud.Main.tdBarTick();
   }
   static function tdBarTick()
   {
      var bar = Riot.Hud.Main.tdBar;
      if(!bar._visible)
      {
         return undefined;
      }
      var r = Stage.visibleRect;
      bar._x = r.x + r.width / 2;
      bar._y = r.y + 4;
      var text = Riot.Hud.Main.tdBarNext;
      if(Riot.Hud.Main.tdBarEnd >= 0)
      {
         text += " : " + Math.max(0,Math.ceil((Riot.Hud.Main.tdBarEnd - getTimer()) / 1000)) + " s";
      }
      Riot.Hud.Main.tdPut(bar.next,text);
   }
   static function tdHeard(value)
   {
      if(value == null)
      {
         return false;
      }
      var line = String(value);
      var at = line.indexOf("[TDA]");
      if(at < 0)
      {
         return false;
      }
      line = line.substring(at + 5);
      var tag = line.indexOf("</font>");
      if(tag >= 0)
      {
         line = line.substring(0,tag);
      }
      // The client ends a line with blanks of its own.
      while(line.length > 0 && line.charCodeAt(line.length - 1) <= 32)
      {
         line = line.substring(0,line.length - 1);
      }
      var part = line.split("|");
      if(part[0] == "bar")
      {
         Riot.Hud.Main.tdBarHeard(part);
      }
      else if(part[0].substring(0,3) == "tip")
      {
         Riot.Hud.Main.tdTipHeard(part);
      }
      else if(part[0] == "open")
      {
         Riot.Hud.Main.tdTitle = part[1];
         Riot.Hud.Main.tdCards = [];
         Riot.Hud.Main.tdButton = null;
      }
      else if(part[0] == "button")
      {
         Riot.Hud.Main.tdButton = {slot:Number(part[1]),label:part[2]};
      }
      else if(part[0] == "card")
      {
         Riot.Hud.Main.tdCards[Number(part[1])] = {tier:Number(part[2]),icon:part[3],name:part[4],text:""};
      }
      else if(part[0] == "text")
      {
         Riot.Hud.Main.tdCards[Number(part[1])].text += part[2];
      }
      else if(part[0] == "show")
      {
         Riot.Hud.Main.tdOpen = true;
         Riot.Hud.Main.tdBuild();
      }
      else if(part[0] == "close")
      {
         Riot.Hud.Main.tdOpen = false;
         Riot.Hud.Main.tdRoot._visible = false;
      }
      return true;
   }
   static function tdPlace()
   {
      var root = Riot.Hud.Main.tdRoot;
      if(!Riot.Hud.Main.tdOpen)
      {
         return undefined;
      }
      var r = Stage.visibleRect;
      root._x = r.x + r.width / 2;
      root._y = r.y + r.height * 0.4;
   }
   static function tdBox(clip, x, y, w, h, fill, alpha, line, thick)
   {
      clip.lineStyle(thick,line,100);
      clip.beginFill(fill,alpha);
      clip.moveTo(x,y);
      clip.lineTo(x + w,y);
      clip.lineTo(x + w,y + h);
      clip.lineTo(x,y + h);
      clip.lineTo(x,y);
      clip.endFill();
   }
   static function tdText(clip, text, x, y, w, h, size, color, align)
   {
      var d = clip.getNextHighestDepth();
      var tf = clip.createTextField("t" + d,d,x,y,w,h);
      tf.embedFonts = true;
      tf.selectable = false;
      tf.multiline = true;
      tf.wordWrap = true;
      tf.antiAliasType = "advanced";
      tf.text = text;
      var fmt = new TextFormat();
      var f = Riot.Hud.Main.hud.chatBox.fontFace;
      fmt.font = f == null ? Riot.Hud.Main.localFont : f;
      fmt.size = size;
      fmt.color = color;
      fmt.align = align;
      tf.setTextFormat(fmt);
      tf.look = fmt;
      return tf;
   }
   static function tdCardFace(c, hot)
   {
      c.clear();
      Riot.Hud.Main.tdBox(c,0,0,200,236,hot ? 2371649 : 1053720,94,c.line,hot ? 3 : 2);
      Riot.Hud.Main.tdBox(c,67,17,66,66,0,100,c.line,1);
   }
   static function tdButtonFace(b, hot)
   {
      b.clear();
      Riot.Hud.Main.tdBox(b,0,0,260,24,hot ? 2371649 : 1053720,94,6968125,hot ? 2 : 1);
   }
   static function tdPick(slot)
   {
      Riot.Hud.Main.tdOpen = false;
      Riot.Hud.Main.tdRoot._visible = false;
      fscommand("Press_SendAll","!td pick " + slot);
   }
   static function tdBuild()
   {
      var root = Riot.Hud.Main.tdRoot;
      for(var old in root)
      {
         if(typeof root[old] == "movieclip")
         {
            root[old].removeMovieClip();
         }
      }
      var panel = root.createEmptyMovieClip("panel",1);
      Riot.Hud.Main.tdBox(panel,-330,-160,660,Riot.Hud.Main.tdButton == null ? 310 : 344,460551,80,6968125,1);
      Riot.Hud.Main.tdText(panel,Riot.Hud.Main.tdTitle,-330,-152,660,26,17,15786192,"center");
      var i = 0;
      while(i < Riot.Hud.Main.tdCards.length)
      {
         var data = Riot.Hud.Main.tdCards[i];
         var c = panel.createEmptyMovieClip("card" + i,10 + i);
         c._x = -315 + i * 215;
         c._y = -112;
         c.slot = i;
         c.line = Riot.Hud.Main.tdTiers[data.tier];
         Riot.Hud.Main.tdCardFace(c,false);
         var holder = c.createEmptyMovieClip("holder",1);
         holder._x = 68;
         holder._y = 18;
         holder.createEmptyMovieClip("img",1);
         loadMovie(data.icon,holder.img);
         Riot.Hud.Main.tdText(c,data.name,6,92,188,24,15,c.line,"center");
         Riot.Hud.Main.tdText(c,data.text,12,120,176,112,12,14211288,"center");
         c.onRollOver = function()
         {
            Riot.Hud.Main.tdCardFace(this,true);
         };
         c.onRollOut = c.onReleaseOutside = function()
         {
            Riot.Hud.Main.tdCardFace(this,false);
         };
         c.onRelease = function()
         {
            Riot.Hud.Main.tdPick(this.slot);
         };
         i++;
      }
      if(Riot.Hud.Main.tdButton != null)
      {
         var b = panel.createEmptyMovieClip("button",20);
         b._x = -130;
         b._y = 142;
         b.slot = Riot.Hud.Main.tdButton.slot;
         Riot.Hud.Main.tdButtonFace(b,false);
         Riot.Hud.Main.tdText(b,Riot.Hud.Main.tdButton.label,0,2,260,20,13,14211288,"center");
         b.onRollOver = function()
         {
            Riot.Hud.Main.tdButtonFace(this,true);
         };
         b.onRollOut = b.onReleaseOutside = function()
         {
            Riot.Hud.Main.tdButtonFace(this,false);
         };
         b.onRelease = function()
         {
            Riot.Hud.Main.tdPick(this.slot);
         };
      }
      Riot.Hud.Main.tdPlace();
      root._visible = true;
   }
