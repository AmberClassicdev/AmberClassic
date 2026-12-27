   // Personal tower defense mode: up to three cards in the middle of the screen (one alone at the left), built from chat lines that hold "[TDA]" and never shown in
   // the chat. Lines: "open|title", "card|slot|tier|icon|name", "text|slot|description", "button|slot|label" (one, under the
   // cards), "show", "close". A click sends "!td pick <slot>".
   // The bar at the top: "bar|wave|lives|next|seconds|button" (seconds -1: no countdown), "bar" alone takes it away. It counts down by
   // itself, and its button sends "!wave".
   // The tip beside the mouse, on a tower of the map. "tipcam|x|y|z|dx|dy|dz" is the camera (the direction in ten-thousandths),
   // "tiptower|n|root|x|y|z|height|width" a tower, "tipgone|n" takes it away. When the mouse rests on one, the movie sends
   // "!td tip <root>" and gets "tip|n|title|right", "tiptext|text" (several, one after the other; "^" starts a new line), "tipshow".
   // A tower of the bar at the bottom has its place plus one for n. As little as can be is sent: a line that goes while Enter is held
   // closes the chat the player is opening, and none goes while the player types (tdSend).
   // The bar of the towers at the bottom: "shop|n|icon|price" (one per tower, asked for with "!td shop list n", some from tower n on), "purse|bits|towers"
   // (it is there, with so many towers, and bit n says that tower n can be paid), "shopflip" hides it or brings it back. The mouse on a tower sends "!td shop about n", answered by a tip.
   // A click takes the tower: "!td shop aim n x y aspect" as the mouse moves, answered by "ring|free|across|up|down|foot" (thousandths of the
   // screen's height), then "!td shop put n x y aspect", answered by "shopdone" or "shopsay|why not" ("shopsay|text|1" for good news). A right click lets go of it.
   static var tdShop;
   static var tdShopHidden = false;
   static var tdShopCount = 0;
   static var tdShopTotal = 0;
   static var tdShopAsked = -9999;
   static var tdPurse = 0;
   static var tdHot = -1;
   static var tdHand = -1;
   static var tdField;
   static var tdAim;
   static var tdRing = null;
   static var tdSayEnd = 0;
   static var tdMouseSent = "";
   static var tdMouseSentAt = 0;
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
   static var tdTowers = {};
   static var tdCam = null;
   // Half the camera's angle from top to bottom (48.7 degrees), as a tangent; measured on the client.
   static var tdHalf = 0.4526;
   static var tdOver = 0;
   static var tdOverSince = 0;
   static var tdAsked = 0;
   static var tdAskedAt = 0;
   static var tdLookAt = 0;
   // The client has its line of text open: build.py sets it from the client's own two calls.
   static var tdTyping = false;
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
      Riot.Hud.Main.tdShopMake();
      Riot.Hud.Main.tdTip = _root.createEmptyMovieClip("tdTip",_root.getNextHighestDepth());
      Riot.Hud.Main.tdTip._visible = false;
   }
   // The mouse is on the map: not on the cards, the bar at the top, the panels at the bottom or the minimap.
   static function tdOnMap(r, x, y)
   {
      if(Riot.Hud.Main.tdOnCards(x,y) || x < r.x || y < r.y || x > r.x + r.width)
      {
         return false;
      }
      var up = r.y + r.height - y;
      if(up < r.height * 0.13 || (up < r.height * 0.3 && r.x + r.width - x < r.height * 0.3))
      {
         return false;
      }
      if(Riot.Hud.Main.tdOnShop(r,x,y))
      {
         return false;
      }
      return !(Riot.Hud.Main.tdBar._visible && y < r.y + 54 && Math.abs(x - r.x - r.width / 2) < 210);
   }
   // One card stands at the left and leaves the rest of the map to the player; more of them take the whole screen's clicks.
   static function tdOnCards(x, y)
   {
      if(!Riot.Hud.Main.tdOpen || Riot.Hud.Main.tdCards.length > 1)
      {
         return Riot.Hud.Main.tdOpen;
      }
      var root = Riot.Hud.Main.tdRoot;
      return Math.abs(x - root._x) < 150 && y > root._y - 165 && y < root._y + 190;
   }
   static function tdMouseTick()
   {
      var tip = Riot.Hud.Main.tdTip;
      var now = getTimer();
      var r = Stage.visibleRect;
      var x = _root._xmouse;
      var y = _root._ymouse;
      var on = Riot.Hud.Main.tdOnMap(r,x,y);
      if(now >= Riot.Hud.Main.tdLookAt)
      {
         Riot.Hud.Main.tdLookAt = now + 40;
         var over = 0;
         if(Riot.Hud.Main.tdHot >= 0)
         {
            over = Riot.Hud.Main.tdHot + 1;
         }
         else if(on)
         {
            over = Riot.Hud.Main.tdTowerAt(r,x,y);
         }
         if(Riot.Hud.Main.tdHand >= 0)
         {
            over = 0;
         }
         if(over != Riot.Hud.Main.tdOver)
         {
            Riot.Hud.Main.tdOver = over;
            Riot.Hud.Main.tdOverSince = now;
            Riot.Hud.Main.tdAsked = 0;
            tip._visible = false;
         }
      }
      if(tip._visible)
      {
         Riot.Hud.Main.tdTipPlace(r,x,y);
      }
      if(Riot.Hud.Main.tdHand >= 0)
      {
         Riot.Hud.Main.tdAimTick(r,x,y,now,on);
         return undefined;
      }
      if(Riot.Hud.Main.tdOver == 0 || now - Riot.Hud.Main.tdOverSince < 150)
      {
         return undefined;
      }
      // The server keeps a text up to date for ten seconds.
      if(Riot.Hud.Main.tdAsked == Riot.Hud.Main.tdOver && now - Riot.Hud.Main.tdAskedAt < 8000)
      {
         return undefined;
      }
      if(Riot.Hud.Main.tdSend(Riot.Hud.Main.tdHot >= 0 ? "!td shop about " + Riot.Hud.Main.tdHot : "!td tip " + Riot.Hud.Main.tdOver))
      {
         Riot.Hud.Main.tdAsked = Riot.Hud.Main.tdOver;
         Riot.Hud.Main.tdAskedAt = now;
      }
   }
   // A line to the server, false when the player types or holds Enter: it would close the chat and lose the text.
   static function tdSend(line)
   {
      if(Riot.Hud.Main.tdTyping || Key.isDown(13))
      {
         return false;
      }
      fscommand("Press_SendAll",line);
      return true;
   }
   // The tower to ask about under a point of the screen, or 0. The line of sight through that point is measured against each tower, an
   // upright line from its foot to its top; of two that are near enough, the one it passes nearer to for its width.
   static function tdTowerAt(r, x, y)
   {
      var cam = Riot.Hud.Main.tdCam;
      if(cam == null)
      {
         return 0;
      }
      var level = Math.sqrt(cam.dx * cam.dx + cam.dz * cam.dz);
      var across = (2 * (x - r.x) / r.width - 1) * Riot.Hud.Main.tdHalf * r.width / r.height;
      var up = (1 - 2 * (y - r.y) / r.height) * Riot.Hud.Main.tdHalf;
      var sx = cam.dx + across * cam.dz / level - up * cam.dy * cam.dx / level;
      var sy = cam.dy + up * level;
      var sz = cam.dz - across * cam.dx / level - up * cam.dy * cam.dz / level;
      var len = Math.sqrt(sx * sx + sy * sy + sz * sz);
      sx /= len;
      sy /= len;
      sz /= len;
      var best = 0;
      var nearest = 1;
      for(var id in Riot.Hud.Main.tdTowers)
      {
         var t = Riot.Hud.Main.tdTowers[id];
         var fx = t.x - cam.x;
         var fy = t.y - cam.y;
         var fz = t.z - cam.z;
         var along = fx * sx + fy * sy + fz * sz;
         var rise = Math.max(0,Math.min(t.height,(along * sy - fy) / Math.max(0.000001,1 - sy * sy)));
         fy += rise;
         along += rise * sy;
         if(along > 0)
         {
            var miss = Math.sqrt(Math.max(0,fx * fx + fy * fy + fz * fz - along * along)) / t.width;
            if(miss < nearest)
            {
               nearest = miss;
               best = t.root;
            }
         }
      }
      return best;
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
      if(Riot.Hud.Main.tdHot >= 0)
      {
         top = Math.max(r.y + 4,Riot.Hud.Main.tdShop._y - 6 - high);
      }
      tip._x = Math.round(left);
      tip._y = Math.round(top);
   }
   static function tdTipHeard(part)
   {
      var tip = Riot.Hud.Main.tdTip;
      var made = Riot.Hud.Main.tdTipNew;
      if(part[0] == "tipcam" || part[0] == "tiptower" || part[0] == "tipgone")
      {
         Riot.Hud.Main.tdMouseSent = "";
      }
      if(part[0] == "tipcam")
      {
         Riot.Hud.Main.tdCam = {x:Number(part[1]),y:Number(part[2]),z:Number(part[3]),dx:Number(part[4]) / 10000,dy:Number(part[5]) / 10000,dz:Number(part[6]) / 10000};
      }
      else if(part[0] == "tiptower")
      {
         Riot.Hud.Main.tdTowers["n" + part[1]] = {root:Number(part[2]),x:Number(part[3]),y:Number(part[4]),z:Number(part[5]),height:Number(part[6]),width:Number(part[7])};
      }
      else if(part[0] == "tipgone")
      {
         delete Riot.Hud.Main.tdTowers["n" + part[1]];
      }
      else if(part[0] == "tip")
      {
         Riot.Hud.Main.tdTipNew = {tower:Number(part[1]),title:part[2],right:part[3] == null ? "" : part[3],text:""};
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
         Riot.Hud.Main.tdTipNew = null;
         // The mouse has gone on meanwhile.
         if(made.tower != Riot.Hud.Main.tdOver)
         {
            return undefined;
         }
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
         tip._visible = true;
         Riot.Hud.Main.tdTipPlace(Stage.visibleRect,_root._xmouse,_root._ymouse);
      }
   }
   static function tdSpot(r, x, y)
   {
      return " " + Math.round((x - r.x) * 1000 / r.width) + " " + Math.round((y - r.y) * 1000 / r.height) + " " + Math.round(r.width * 1000 / r.height);
   }
   static function tdOnShop(r, x, y)
   {
      var s = Riot.Hud.Main.tdShop;
      if(!s._visible)
      {
         return false;
      }
      var scale = s._xscale / 100;
      return y > s._y - 3 * scale && y < s._y + 117 * scale && Math.abs(x - s._x) < 189 * scale;
   }
   static function tdShopMake()
   {
      // Under the bar: takes the clicks on the map while a tower is in hand.
      var f = _root.createEmptyMovieClip("tdField",_root.getNextHighestDepth());
      Riot.Hud.Main.tdField = f;
      f.beginFill(0,0);
      f.moveTo(-4000,-4000);
      f.lineTo(8000,-4000);
      f.lineTo(8000,8000);
      f.lineTo(-4000,8000);
      f.lineTo(-4000,-4000);
      f.endFill();
      f.useHandCursor = false;
      f._visible = false;
      f.onRelease = function()
      {
         var r = Stage.visibleRect;
         var x = _root._xmouse;
         var y = _root._ymouse;
         if(Riot.Hud.Main.tdOnMap(r,x,y) && !Riot.Hud.Main.tdSend("!td shop put " + Riot.Hud.Main.tdHand + Riot.Hud.Main.tdSpot(r,x,y)))
         {
            Riot.Hud.Main.tdSay("Ferme d'abord le chat");
         }
      };
      // The field keeps the right click from the game: it only lets go of the tower.
      Mouse.addListener({onMouseDown:function(button)
      {
         if(button == 2 && Riot.Hud.Main.tdHand >= 0)
         {
            Riot.Hud.Main.tdTake(-1);
         }
      }});
      var a = _root.createEmptyMovieClip("tdAim",_root.getNextHighestDepth());
      Riot.Hud.Main.tdAim = a;
      a._visible = false;
      a.say = Riot.Hud.Main.tdText(a," ",-180,24,360,20,14,16744576,"center");
      var s = _root.createEmptyMovieClip("tdShop",_root.getNextHighestDepth());
      Riot.Hud.Main.tdShop = s;
      s._visible = false;
      s.onEnterFrame = function()
      {
         Riot.Hud.Main.tdShopTick();
      };
   }
   static function tdShopTick()
   {
      var s = Riot.Hud.Main.tdShop;
      if(Riot.Hud.Main.tdShopCount < Riot.Hud.Main.tdShopTotal && getTimer() - Riot.Hud.Main.tdShopAsked > 1500 && Riot.Hud.Main.tdSend("!td shop list " + Riot.Hud.Main.tdShopCount))
      {
         Riot.Hud.Main.tdShopAsked = getTimer();
      }
      s._visible = Riot.Hud.Main.tdShopTotal > 0 && Riot.Hud.Main.tdShopCount == Riot.Hud.Main.tdShopTotal && !Riot.Hud.Main.tdShopHidden;
      var r = Stage.visibleRect;
      var scale = Math.max(1,r.height / 800);
      s._xscale = s._yscale = scale * 100;
      s._x = Math.round(r.x + r.width / 2);
      s._y = Math.round(r.y + r.height - 252 * scale);
      // An icon has no size until it is there.
      var i = 0;
      while(i < Riot.Hud.Main.tdShopCount)
      {
         var img = s["tower" + i].holder.img;
         if(img._width > 4 && Math.abs(img._width - 38) > 0.5)
         {
            img._width = 38;
            img._height = 38;
         }
         i++;
      }
   }
   static function tdShopFace(c)
   {
      var taken = c.slot == Riot.Hud.Main.tdHand;
      var paid = (Riot.Hud.Main.tdPurse & 1 << c.slot) != 0;
      c.clear();
      Riot.Hud.Main.tdBox(c,0,0,44,55,taken || c.slot == Riot.Hud.Main.tdHot ? 2371649 : 1053720,94,taken ? 13150830 : 6968125,taken ? 2 : 1);
      c.holder._alpha = paid ? 100 : 35;
      if(c.paid !== paid)
      {
         c.paid = paid;
         c.price.look.color = paid ? 13150830 : 12079424;
         c.price.setTextFormat(c.price.look);
      }
   }
   static function tdShopFaces()
   {
      var i = 0;
      while(i < Riot.Hud.Main.tdShopCount)
      {
         Riot.Hud.Main.tdShopFace(Riot.Hud.Main.tdShop["tower" + i]);
         i++;
      }
   }
   static function tdShopAdd(slot, icon, price)
   {
      var s = Riot.Hud.Main.tdShop;
      var c = s.createEmptyMovieClip("tower" + slot,10 + slot);
      c.slot = slot;
      c.createEmptyMovieClip("holder",1);
      c.holder._x = 3;
      c.holder._y = 2;
      c.holder.createEmptyMovieClip("img",1);
      loadMovie(icon,c.holder.img);
      c.price = Riot.Hud.Main.tdText(c,price,0,39,44,16,11,13150830,"center");
      c.onRollOver = function()
      {
         Riot.Hud.Main.tdHot = this.slot;
         Riot.Hud.Main.tdShopFaces();
      };
      c.onRollOut = c.onReleaseOutside = function()
      {
         if(Riot.Hud.Main.tdHot == this.slot)
         {
            Riot.Hud.Main.tdHot = -1;
         }
         Riot.Hud.Main.tdShopFaces();
      };
      c.onRelease = function()
      {
         Riot.Hud.Main.tdTake(this.slot == Riot.Hud.Main.tdHand ? -1 : this.slot);
      };
      // Two rows of eight.
      c._x = (slot % 8 - 4) * 46 + 1;
      c._y = Math.floor(slot / 8) * 57;
      Riot.Hud.Main.tdShopCount++;
      // At once for the next ones.
      if(Riot.Hud.Main.tdShopCount % 4 == 0)
      {
         Riot.Hud.Main.tdShopAsked = -9999;
      }
      Riot.Hud.Main.tdShopFaces();
   }
   // Takes a tower in hand; -1 lets go of it.
   static function tdTake(slot)
   {
      Riot.Hud.Main.tdHand = slot;
      Riot.Hud.Main.tdRing = null;
      Riot.Hud.Main.tdSayEnd = 0;
      Riot.Hud.Main.tdMouseSent = "";
      Riot.Hud.Main.tdField._visible = slot >= 0;
      Riot.Hud.Main.tdAim._visible = false;
      Riot.Hud.Main.tdShopFaces();
   }
   static function tdOval(clip, y, w, h, line, thick, fill, alpha)
   {
      clip.lineStyle(thick,line,90);
      clip.beginFill(fill,alpha);
      clip.moveTo(w,y);
      var i = 1;
      while(i <= 16)
      {
         var a = i * Math.PI / 8;
         var m = a - Math.PI / 16;
         var k = Math.cos(Math.PI / 16);
         clip.curveTo(Math.cos(m) * w / k,y + Math.sin(m) * h / k,Math.cos(a) * w,y + Math.sin(a) * h);
         i++;
      }
      clip.endFill();
   }
   static function tdAimTick(r, x, y, now, on)
   {
      var a = Riot.Hud.Main.tdAim;
      var ring = Riot.Hud.Main.tdRing;
      a._visible = on && ring != null;
      // Off the map, the clicks are for what is there.
      Riot.Hud.Main.tdField._visible = on;
      a._x = x;
      a._y = y;
      a.say._visible = now < Riot.Hud.Main.tdSayEnd;
      if(!on || now - Riot.Hud.Main.tdMouseSentAt < 70)
      {
         return undefined;
      }
      // What changes the answer under a still mouse (the camera, a tower, the gold) empties tdMouseSent; a lost answer is asked for again.
      var line = "!td shop aim " + Riot.Hud.Main.tdHand + Riot.Hud.Main.tdSpot(r,x,y);
      if(line == Riot.Hud.Main.tdMouseSent && now - Riot.Hud.Main.tdMouseSentAt < 2000)
      {
         return undefined;
      }
      if(Riot.Hud.Main.tdSend(line))
      {
         Riot.Hud.Main.tdMouseSent = line;
         Riot.Hud.Main.tdMouseSentAt = now;
      }
   }
   // A word beside the tower in hand.
   static function tdSay(text, good)
   {
      Riot.Hud.Main.tdAim.say.look.color = good ? 8441999 : 16744576;
      Riot.Hud.Main.tdPut(Riot.Hud.Main.tdAim.say,text);
      Riot.Hud.Main.tdSayEnd = getTimer() + 2000;
   }
   static function tdShopHeard(part)
   {
      if(part[0] == "shop")
      {
         // In their order, each once: a lost one is asked for again.
         if(Number(part[1]) == Riot.Hud.Main.tdShopCount)
         {
            Riot.Hud.Main.tdShopAdd(Number(part[1]),part[2],part[3]);
         }
      }
      else if(part[0] == "purse")
      {
         Riot.Hud.Main.tdPurse = Number(part[1]);
         Riot.Hud.Main.tdMouseSent = "";
         Riot.Hud.Main.tdShopTotal = Number(part[2]);
         Riot.Hud.Main.tdShopFaces();
      }
      else if(part[0] == "shopflip")
      {
         Riot.Hud.Main.tdShopHidden = !Riot.Hud.Main.tdShopHidden;
         Riot.Hud.Main.tdHot = -1;
         Riot.Hud.Main.tdTake(-1);
      }
      else if(part[0] == "shopdone")
      {
         Riot.Hud.Main.tdTake(-1);
      }
      else if(part[0] == "shopsay")
      {
         // A third part: good news, not a refusal.
         Riot.Hud.Main.tdSay(part[1],part[2] == "1");
      }
      else if(part[0] == "ring" && Riot.Hud.Main.tdHand >= 0)
      {
         var high = Stage.visibleRect.height / 1000;
         var free = part[1] == "1";
         var a = Riot.Hud.Main.tdAim;
         var up = Number(part[3]) * high;
         var down = Number(part[4]) * high;
         var foot = Number(part[5]) * high;
         Riot.Hud.Main.tdRing = part;
         a.clear();
         Riot.Hud.Main.tdOval(a,(down - up) / 2,Number(part[2]) * high,(up + down) / 2,free ? 8181888 : 14698560,2,free ? 8181888 : 14698560,12);
         Riot.Hud.Main.tdOval(a,0,foot,foot * (up + down) / 2 / Number(part[2]) / high,free ? 8181888 : 14698560,2,free ? 8181888 : 14698560,45);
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
      if(part[0] == "purse" || part[0] == "ring" || part[0].substring(0,4) == "shop")
      {
         Riot.Hud.Main.tdShopHeard(part);
      }
      else if(part[0] == "bar")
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
      root._x = Riot.Hud.Main.tdCards.length == 1 ? r.x + 155 : r.x + r.width / 2;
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
      var one = Riot.Hud.Main.tdCards.length == 1;
      Riot.Hud.Main.tdBox(panel,one ? -145 : -330,-160,one ? 290 : 660,Riot.Hud.Main.tdButton == null ? 310 : 344,460551,80,6968125,1);
      Riot.Hud.Main.tdText(panel,Riot.Hud.Main.tdTitle,one ? -145 : -330,-152,one ? 290 : 660,26,17,15786192,"center");
      var i = 0;
      while(i < Riot.Hud.Main.tdCards.length)
      {
         var data = Riot.Hud.Main.tdCards[i];
         var c = panel.createEmptyMovieClip("card" + i,10 + i);
         c._x = one ? -100 : -315 + i * 215;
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
