mergeInto(LibraryManager.library,{
  StreetInput:function(index){
    var input=window.streetInput;
    if(!input)return 0;
    var val=input[index]||0;
    if(index===2||index===3||index===4||index===5||index===9)input[index]=0;
    return val;
  },
  StreetHUD:function(mode,speed){
    if(window.streetHUD)window.streetHUD(mode,speed);
  }
});
