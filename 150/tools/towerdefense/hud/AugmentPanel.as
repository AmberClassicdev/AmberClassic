   // Personal tower defense mode: three cards in the middle of the screen, built from chat lines that hold "[TDA]" and never shown in
   // the chat. Lines: "open|title", "card|slot|tier|icon|name", "text|slot|description", "button|slot|label" (one, under the
   // cards), "show", "close". A click sends "!td pick <slot>".
   static var tdRoot;
   static var tdCards = [];
   static var tdTitle = "";
   static var tdButton = null;
   static var tdOpen = false;
   static var tdTiers = [10465470,13150830,12025824];
   static function tdInit()
   {
      Riot.Hud.Main.tdRoot = _root.createEmptyMovieClip("tdAugments",_root.getNextHighestDepth());
      Riot.Hud.Main.tdRoot._visible = false;
      Riot.Hud.Main.tdRoot.onEnterFrame = function()
      {
         Riot.Hud.Main.tdPlace();
      };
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
      if(part[0] == "open")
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
      Riot.Hud.Main.tdBox(b,0,0,180,24,hot ? 2371649 : 1053720,94,6968125,hot ? 2 : 1);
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
         b._x = -90;
         b._y = 142;
         b.slot = Riot.Hud.Main.tdButton.slot;
         Riot.Hud.Main.tdButtonFace(b,false);
         Riot.Hud.Main.tdText(b,Riot.Hud.Main.tdButton.label,0,2,180,20,13,14211288,"center");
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
