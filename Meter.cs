using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Reflection;
using System.Threading.Tasks;
using Dict=System.Collections.Generic.Dictionary<string,object>;

class Quota {
 public DateTimeOffset Time,Reset;
 public double Left;
 public static void Parse(Entry e,Dict payload,DateTimeOffset time){
  object raw;
  if(!payload.TryGetValue("rate_limits",out raw))return;
  var limits=raw as Dict;
  if(limits==null || (limits.TryGetValue("limit_id",out raw)&&raw!=null&&raw.ToString()!="codex"))return;
  foreach(string key in new[]{"primary","secondary"}){
   if(!limits.TryGetValue(key,out raw))continue;
   var d=raw as Dict;
   int mins;double used;long stamp;
   if(d==null||!d.TryGetValue("window_minutes",out raw)||!int.TryParse(""+raw,out mins)||
      (mins!=300&&mins!=10080)||!d.TryGetValue("used_percent",out raw)||!double.TryParse(""+raw,out used)||double.IsNaN(used)||used<0||used>100)continue;
   var q=new Quota{Time=time,Left=100-used};
   if(d.TryGetValue("resets_at",out raw)&&long.TryParse(""+raw,out stamp)&&stamp>0&&stamp<253402300800L)
    q.Reset=new DateTimeOffset(1970,1,1,0,0,0,TimeSpan.Zero).AddSeconds(stamp);
   if(mins==300&&(e.Five==null||e.Five.Time<time))e.Five=q;
   if(mins==10080&&(e.Week==null||e.Week.Time<time))e.Week=q;
  }
 }
}
class Entry {
 public Quota Five,Week;
 public string Title {get;set;}
 public string Key,Id;
 public long Size,Stamp;
 public DateTimeOffset Time;
 public long N,C;
 public List<double> Rates=new List<double>();
 public bool Error;
}
class Meter {
 static string home=Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static string selected="";
 static Dictionary<string,Entry> cache=new Dictionary<string,Entry>();
 static Window w;
 static ComboBox box;
 static bool busy,updating;
 static T Find<T>(string name) where T:FrameworkElement {return (T)w.FindName(name);}
 static void Set(string key,string s){Find<TextBlock>(key).Text=s;}
 static bool Counts(Dict d,out long n,out long c){
  n=c=0;
  return d!=null && d.ContainsKey("input_tokens") && d.ContainsKey("cached_input_tokens") &&
   long.TryParse(""+d["input_tokens"],out n)&&long.TryParse(""+d["cached_input_tokens"],out c)&&n>0&&c>=0&&c<=n;
 }
 static FileStream Open(string f){return File.Open(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);}
 static void Read(Entry item){
  using(var f=Open(item.Key)){
   long end=f.Length;
   string tail="";
   long prev=-1;
   while(end>0 && item.Rates.Count<20){
    int len=(int)Math.Min(65536L,end); end-=len; f.Position=end;
    byte[] b=new byte[len]; int read=f.Read(b,0,len);
    string[] lines=(Encoding.UTF8.GetString(b,0,read)+tail).Split('\n');
    tail=lines[0];
    for(int i=lines.Length-1;i>=(end==0?0:1)&&item.Rates.Count<20;i--){
     string s=lines[i];
     if(!s.Contains("\"token_count\""))continue;
     try{
      var row=json.Deserialize<Dict>(s);
      if((string)row["type"]!="event_msg")continue;
      var a=(Dict)row["payload"];
      if((string)a["type"]!="token_count")continue;
      DateTimeOffset eventTime;
      if(DateTimeOffset.TryParse(""+row["timestamp"],out eventTime))Quota.Parse(item,a,eventTime);
      if(!a.ContainsKey("info")||a["info"]==null)continue;
      var info=(Dict)a["info"];
      long n,c;
      if(!Counts((Dict)info["total_token_usage"],out n,out c)||prev==n)continue;
      DateTimeOffset t;
      if(!DateTimeOffset.TryParse(""+row["timestamp"],out t))continue;
      if(item.N==0){item.N=n;item.C=c;item.Time=t;}
      prev=n;
      long x,y;
      item.Rates.Add(info.ContainsKey("last_token_usage")&&Counts((Dict)info["last_token_usage"],out x,out y)?(double)y/x:-1);
     }catch(Exception){continue;}
    }
   }
  }
 }
 static List<Entry> Scan(){
  var names=new Dictionary<string,string>();
  var index=Path.Combine(home,"session_index.jsonl");
  if(File.Exists(index)){
   try{using(var r=new StreamReader(Open(index))){
    string line;
    while((line=r.ReadLine())!=null){
     try{var o=json.Deserialize<Dict>(line);names[(string)o["id"]]=(string)o["thread_name"];}catch(Exception){}
    }
   }}catch(IOException){}
  }
  var all=new List<Entry>();
  var dir=Path.Combine(home,"sessions");
  if(!Directory.Exists(dir))return all;
  foreach(string path in Directory.EnumerateFiles(dir,"rollout-*.jsonl",SearchOption.AllDirectories)){
   var m=Regex.Match(Path.GetFileName(path),@"[a-f0-9]{8}(-[a-f0-9]{4}){3}-[a-f0-9]{12}",RegexOptions.IgnoreCase);
   if(!m.Success)continue;
   var file=new FileInfo(path);
   string id=m.Value,name;
   if(!names.TryGetValue(id,out name)||String.IsNullOrWhiteSpace(name))name=Path.GetFileName(path).Substring(8,16).Replace("T"," ");
   name=name.Replace("\n"," ").Replace("\r"," ");
   var v=new Entry{Key=path,Id=id,Title=id.Substring(0,8)+"   "+(name.Length>20?name.Substring(0,20)+"…":name)};
   try{
    v.Size=file.Length;v.Stamp=file.LastWriteTimeUtc.Ticks;
    Entry old;
    if(cache.TryGetValue(path,out old)&&old.Size==v.Size&&old.Stamp==v.Stamp&&old.Title==v.Title)v=old;
    else {Read(v);cache[path]=v;}
   }catch(IOException){v.Error=true;}catch(UnauthorizedAccessException){v.Error=true;}
   all.Add(v);
  }
  return all.OrderByDescending(x=>x.Time).ThenByDescending(x=>x.Stamp).ToList();
 }
 static string Pct(double n){return n<0?"—":(100*n).ToString("F2")+"%";}
 static void Draw(Entry a){
  bool ok=a!=null&&a.N>0;
  double rate=ok?(double)a.C/a.N:-1;
  var rs=ok?a.Rates:new List<double>();
  string last=Pct(rs.Count>0?rs[0]:-1);
  Set("Rate",Pct(rate));Set("Last",last);
  Set("Compact","累计 "+Pct(rate)+"     上次 "+last);
  Set("Total",ok?a.N.ToString("N0"):"—");
  Set("Hits",ok?a.C.ToString("N0"):"—");
  Set("Miss",ok?(a.N-a.C).ToString("N0"):"—");
  double angle=Math.Min(rate,0.99999)*2*Math.PI;
  var arc=Find<System.Windows.Shapes.Path>("Arc");
  arc.Data=rate<=0?null:new PathGeometry(new[]{new PathFigure(new Point(76,11),new PathSegment[]{
    new ArcSegment(new Point(76+65*Math.Sin(angle),76-65*Math.Cos(angle)),new Size(65,65),0,rate>0.5,SweepDirection.Clockwise,true)},false)});
  var bars=Find<Panel>("Bars");bars.Children.Clear();
  for(int j=19;j>=0;j--){
   double r=j<rs.Count?rs[j]:-1;
   var bg=new Border{Margin=new Thickness(2,0,2,0),CornerRadius=new CornerRadius(3),Background=new SolidColorBrush(Color.FromRgb(233,228,248))};
   if(r>=0){
    bg.ToolTip="倒数第 "+(j+1)+" 次  "+Pct(r);
    bg.Child=new Border{CornerRadius=new CornerRadius(3),VerticalAlignment=VerticalAlignment.Bottom,Height=Math.Max(2,54*r),Background=new LinearGradientBrush(j==0?Color.FromRgb(162,130,215):Color.FromRgb(209,199,242),j==0?Color.FromRgb(100,64,158):Color.FromRgb(147,124,201),90)};
   }
   bars.Children.Add(bg);
  }
  Set("Status",a==null?"未找到本地会话":a.Error?"无法读取日志，正在重试":!ok?"等待此会话的用量记录":a.Id.Substring(0,8)+"   ·   统计于 "+a.Time.LocalDateTime.ToString("MM-dd HH:mm:ss")+"   ·   每 2 秒刷新");
 }
 static void ShowQuota(string name,Quota q){
  bool known=q!=null&&q.Reset!=default(DateTimeOffset);
  bool expired=known&&q.Reset<=DateTimeOffset.Now;
  bool ok=q!=null&&!expired;
  Set(name+"Value",ok?q.Left.ToString("0.#")+"%":"—");
  Set(name+"Reset",q==null?"暂无额度数据":expired?"已到重置时间，待更新":known?q.Reset.LocalDateTime.ToString("MM-dd HH:mm")+" 重置":"重置时间未知");
  var bar=Find<Border>(name+"Bar");
  bar.RenderTransform=new ScaleTransform(ok?q.Left/100:0,1);
  bar.Background=new SolidColorBrush(ok&&q.Left<=15?Color.FromRgb(188,83,116):Color.FromRgb(143,112,202));
  Find<StackPanel>(name+"Card").ToolTip=q==null?"等待 Codex 返回额度":"本机 Codex 额度记录  "+q.Time.LocalDateTime.ToString("MM-dd HH:mm:ss")+(ok?"\n已用 "+(100-q.Left).ToString("0.#")+"%":"");
 }
 static void Quotas(List<Entry> list){
  ShowQuota("Five",list.Select(e=>e.Five).Where(q=>q!=null).OrderByDescending(q=>q.Time).FirstOrDefault());
  ShowQuota("Week",list.Select(e=>e.Week).Where(q=>q!=null).OrderByDescending(q=>q.Time).FirstOrDefault());
 }
 static List<Entry> current;
 static void Apply(List<Entry> list){
  Quotas(list); if(box.IsDropDownOpen || (current!=null && current.SequenceEqual(list)))return;
  current=list;
  updating=true;
  var match=list.FirstOrDefault(v=>v.Key==selected||v.Id==selected);
  if(match==null&&selected!=""&&selected.Length>36){
   match=new Entry{Key=selected,Title="所选会话已移除",Error=true};list.Add(match);
  }
  selected=match==null?"":match.Key;
  var auto=new Entry{Key="",Title="自动 · 最新用量记录"};
  box.ItemsSource=new[]{auto}.Concat(list).ToList();
  box.SelectedItem=match??auto;
  updating=false;
  Draw(match??list.FirstOrDefault());
 }
 static async void Refresh(){
  if(busy||box.IsDropDownOpen)return;
  busy=true;
  try{Apply(await Task.Run(()=>Scan()));}catch(Exception e){Set("Status","刷新失败  "+e.Message);}
  finally{busy=false;}
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref uint value,int size);
 static void StyleFrame(){
  var handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;
  var source=System.Windows.Interop.HwndSource.FromHwnd(handle);
  if(source!=null && source.CompositionTarget!=null)
   source.CompositionTarget.BackgroundColor=((SolidColorBrush)w.Background).Color;
  // Windows 11 DWMWA_BORDER_COLOR = DWMWA_COLOR_NONE. Older systems ignore this.
  uint none=0xfffffffe;
  DwmSetWindowAttribute(handle,34,ref none,sizeof(uint));
 }
 [STAThread] static int Main(string[] args){
  try{
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("main"))w=(Window)XamlReader.Load(s);
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("dragon")){
    var pic=new BitmapImage();pic.BeginInit();pic.CacheOption=BitmapCacheOption.OnLoad;pic.DecodePixelWidth=320;pic.StreamSource=stream;pic.EndInit();pic.Freeze();
    Find<Image>("Dragon").Source=pic;
   }
   w.SourceInitialized+=(s,e)=>StyleFrame();
   box=Find<ComboBox>("Sessions");
   box.SelectionChanged+=(s,e)=>{if(!updating && box.SelectedItem!=null){
    var choice=(Entry)box.SelectedItem;selected=choice.Key;Draw(selected==""?current.FirstOrDefault():choice);
   }};
   var pin=Find<CheckBox>("Pin");pin.Click+=(s,e)=>w.Topmost=pin.IsChecked==true;
   var mini=Find<CheckBox>("Mini");mini.Checked+=(s,e)=>{
    bool small=mini.IsChecked==true;
    Find<Grid>("Full").Visibility=small?Visibility.Collapsed:Visibility.Visible;
    Find<TextBlock>("Compact").Visibility=small?Visibility.Visible:Visibility.Collapsed;
   };
   mini.Unchecked+=(s,e)=>{Find<Grid>("Full").Visibility=Visibility.Visible;Find<TextBlock>("Compact").Visibility=Visibility.Collapsed;}; 
   if(args.Length>0&&args[0]=="--test"){
    mini.IsChecked=args.Length>1;
    Apply(Scan());
    var ui=(FrameworkElement)w.Content;
    ui.Measure(new Size(386,1000));ui.Arrange(new Rect(0,0,386,ui.DesiredSize.Height));ui.UpdateLayout();
    var bmp=new RenderTargetBitmap(386,(int)Math.Ceiling(ui.ActualHeight)+40,96,96,PixelFormats.Pbgra32);
    var dv=new DrawingVisual();
    using(var c=dv.RenderOpen()){c.DrawRectangle(w.Background,null,new Rect(0,0,386,700));c.DrawRectangle(new VisualBrush(ui),null,new Rect(22,18,ui.ActualWidth,ui.ActualHeight));}
    bmp.Render(dv);
    var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
    using(var f=File.Create(args.Length>1?"mini.png":"preview.png"))enc.Save(f);
    File.WriteAllText("check.txt",Find<TextBlock>("Rate").Text+" "+Find<TextBlock>("Last").Text+" "+Find<TextBlock>("FiveValue").Text+" "+Find<TextBlock>("WeekValue").Text); return 0;
   }
   var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
   timer.Tick+=(s,e)=>Refresh();
   w.Loaded+=(s,e)=>{Refresh();timer.Start();};
   w.ShowDialog();return 0;
  }catch(Exception ex){if(args.Length>0)File.WriteAllText("check.log",ex.ToString());else MessageBox.Show(ex.Message);return 1;}
 }
}






