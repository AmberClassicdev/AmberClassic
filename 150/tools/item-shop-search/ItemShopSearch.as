// The search box of the 1.0.0.150 item shop: our members of the class Riot.ItemShop.Main (README.md).
   static var searchClip;
   static var searchField;
   static var searchProbe;
   static var searchText = "";
   static var searchShown = "";
   static var searchNames = {};
   static var searchReady = false;
   static var searchFocus = false;
   static var searchOn = false;
   static var searchWait = 0;
   static var searchTick = 0;
   static function searchInit()
   {
      _global.amberSearchState = Riot.ItemShop.Main.searchState;
      _global.amberSearchKey = Riot.ItemShop.Main.searchKey;
      var box = Riot.ItemShop.Main.itemShop.graphics.createEmptyMovieClip("amberSearch",50000);
      Riot.ItemShop.Main.searchClip = box;
      box._x = 300;
      box._y = 246;
      box._visible = false;
      Riot.ItemShop.Main.searchDraw(6052956);
      var field = box.createTextField("t",1,6,3,218,24);
      field.selectable = false;
      field.embedFonts = true;
      var format = new TextFormat();
      format.font = Riot.ItemShop.Main.itemShop.cmpCategories.txShopTitle.font;
      format.size = 18;
      field.setNewTextFormat(format);
      Riot.ItemShop.Main.searchField = field;
      Riot.ItemShop.Main.searchProbe = box.createTextField("p",2,0,0,400,24);
      Riot.ItemShop.Main.searchProbe._visible = false;
      box.useHandCursor = false;
      box.onPress = function()
      {
      };
      box.onMouseDown = function()
      {
         Riot.ItemShop.Main.searchMouse();
      };
      box.onEnterFrame = function()
      {
         Riot.ItemShop.Main.searchFrame();
      };
   }
   static function searchDraw(line)
   {
      var box = Riot.ItemShop.Main.searchClip;
      box.clear();
      box.lineStyle(1,line,100);
      box.beginFill(657930,95);
      box.moveTo(0,0);
      box.lineTo(230,0);
      box.lineTo(230,28);
      box.lineTo(0,28);
      box.lineTo(0,0);
      box.endFill();
   }
   static function searchState(value)
   {
      Riot.ItemShop.Main.searchReady = true;
      Riot.ItemShop.Main.searchClip._visible = true;
      var focus = Number(value) == 1;
      if(focus != Riot.ItemShop.Main.searchFocus)
      {
         Riot.ItemShop.Main.searchFocus = focus;
         Riot.ItemShop.Main.searchDraw(!focus ? 6052956 : 13150830);
         Riot.ItemShop.Main.searchTick = 0;
         if(focus)
         {
            Riot.ItemShop.Main.searchSet("");
         }
      }
   }
   static function searchMouse()
   {
      var box = Riot.ItemShop.Main.searchClip;
      if(!Riot.ItemShop.Main.searchReady || !Riot.ItemShop.Main.itemShop.graphics._visible)
      {
         return undefined;
      }
      if(box._xmouse >= 0 && box._xmouse <= 230 && box._ymouse >= 0 && box._ymouse <= 28)
      {
         DDW.Communication.Comm.send("Press_currentItem","1");
      }
      else if(Riot.ItemShop.Main.searchFocus)
      {
         DDW.Communication.Comm.send("Press_currentItem","0");
      }
   }
   static function searchKey(value)
   {
      var code = Number(value);
      var text = Riot.ItemShop.Main.searchText;
      if(code == 13)
      {
         DDW.Communication.Comm.send("Press_currentItem","0");
      }
      else if(code == 8)
      {
         Riot.ItemShop.Main.searchSet(text.substring(0,text.length - 1));
      }
      else if(code == 32 && (text == "" || text.charAt(text.length - 1) == " "))
      {
      }
      else if(code >= 32 && (code < 127 || code > 159) && text.length < 24)
      {
         Riot.ItemShop.Main.searchSet(text + String.fromCharCode(code));
      }
   }
   static function searchSet(text)
   {
      if(text == Riot.ItemShop.Main.searchText)
      {
         return undefined;
      }
      Riot.ItemShop.Main.searchText = text;
      Riot.ItemShop.Main.searchTick = 0;
      if(text.length < 2 && !Riot.ItemShop.Main.searchOn && Riot.ItemShop.Main.searchWait == 0)
      {
         return undefined;
      }
      if(Riot.ItemShop.Main.searchWait == 0)
      {
         Riot.ItemShop.Main.itemShop.cmpCategories.cmpItemChoices.exit();
      }
      Riot.ItemShop.Main.searchWait = getTimer() + 250;
   }
   static function searchFrame()
   {
      var shop = Riot.ItemShop.Main.itemShop;
      Riot.ItemShop.Main.searchTick = Riot.ItemShop.Main.searchTick + 1;
      if(!Riot.ItemShop.Main.searchReady)
      {
         if(Riot.ItemShop.Main.searchTick % 15 == 0)
         {
            DDW.Communication.Comm.send("Press_currentItem","?");
         }
         return undefined;
      }
      if(Riot.ItemShop.Main.searchWait > 0)
      {
         if(getTimer() >= Riot.ItemShop.Main.searchWait)
         {
            Riot.ItemShop.Main.searchWait = 0;
            Riot.ItemShop.Main.searchApply();
         }
      }
      else if(Riot.ItemShop.Main.searchOn && shop.cmpCategories._targetIndexes[0] != "amber")
      {
         Riot.ItemShop.Main.searchOn = false;
         Riot.ItemShop.Main.searchText = "";
      }
      var shown = Riot.ItemShop.Main.searchText;
      var color = 16777215;
      if(Riot.ItemShop.Main.searchFocus)
      {
         shown += Riot.ItemShop.Main.searchTick % 30 >= 15 ? "" : "|";
      }
      else if(shown == "")
      {
         shown = "Search";
         color = 9079434;
      }
      if(shown != Riot.ItemShop.Main.searchShown)
      {
         Riot.ItemShop.Main.searchShown = shown;
         Riot.ItemShop.Main.searchField.text = shown;
         Riot.ItemShop.Main.searchField.textColor = color;
      }
   }
   static function searchName(id)
   {
      var name = Riot.ItemShop.Main.searchNames["_" + id];
      if(name == null)
      {
         Riot.ItemShop.Main.searchProbe.text = Riot.ItemShop.Communication.ShopItemData.itemData["_" + id].name;
         name = Riot.ItemShop.Main.searchProbe.text.toLowerCase();
         Riot.ItemShop.Main.searchNames["_" + id] = name;
      }
      return name;
   }
   static function searchApply()
   {
      var cats = Riot.ItemShop.Main.itemShop.cmpCategories;
      var data = Riot.ItemShop.Communication.CategoryData.data;
      var words = Riot.ItemShop.Main.searchText.toLowerCase().split(" ");
      cats.cmpItemChoices.exit();
      cats._targetIndexes = [];
      Riot.ItemShop.Main.searchOn = Riot.ItemShop.Main.searchText.length > 1;
      if(Riot.ItemShop.Main.searchOn)
      {
         var seen = {};
         var ids = [];
         var i = 0;
         while(i < data.length)
         {
            var j = 0;
            while(j < data[i][1].length)
            {
               var list = data[i][1][j][1];
               var k = 0;
               while(k < list.length)
               {
                  var id = list[k];
                  if(id > 0 && seen["_" + id] == null)
                  {
                     seen["_" + id] = 1;
                     var name = Riot.ItemShop.Main.searchName(id);
                     var found = true;
                     var w = 0;
                     while(w < words.length)
                     {
                        if(name.indexOf(words[w]) < 0)
                        {
                           found = false;
                        }
                        w = w + 1;
                     }
                     if(found)
                     {
                        ids.push(id);
                     }
                  }
                  k = k + 1;
               }
               j = j + 1;
            }
            i = i + 1;
         }
         var label = "Search (" + ids.length + ")";
         data["amber"] = [label,[[label,ids]]];
         cats._targetIndexes = ["amber",0];
      }
      cats.setCategory();
   }
