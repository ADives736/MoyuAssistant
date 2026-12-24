using System;
using System.Collections.Generic;
using System.IO;

sealed class SudokuGame {
    // A move can also remove pencil marks in any of the 20 related cells.
    sealed class Change {
        public int Index,Previous;
        public int[] Notes;
    }
    readonly Stack<Change> history=new Stack<Change>();
    public readonly int Level;
    public readonly int[] Given,Solution,Values,Notes=new int[81];
    public int Selected,Hints;
    public bool Started;
    public bool CanUndo {get{return history.Count!=0;}}
    public bool Complete {
        get{
            for(int i=0;i<81;i++)if(Values[i]!=Solution[i])return false;
            return true;
        }
    }
    public SudokuGame(SudokuPuzzle puzzle):this(puzzle.Level,puzzle.Given,puzzle.Solution){}
    SudokuGame(int level,int[] given,int[] solution){
        Level=level;Given=given;Solution=solution;Values=(int[])given.Clone();
        Selected=Array.IndexOf(given,0);
    }
    public static int BoxOf(int i){return i/27*3+i%9/3;}
    public static bool Related(int a,int b){return a/9==b/9||a%9==b%9||BoxOf(a)==BoxOf(b);}
    public bool Wrong(int i){return Values[i]!=0&&Values[i]!=Solution[i];}
    public bool Conflict(int i){
        if(Values[i]==0)return false;
        for(int j=0;j<81;j++)if(j!=i&&Values[j]==Values[i]&&Related(i,j))return true;
        return false;
    }
    public int Missing {
        get{int count=0;foreach(int v in Values)if(v==0)count++;return count;}
    }
    public bool Enter(int digit,bool pencil){
        int i=Selected;
        if(Given[i]!=0||digit<0||digit>9||Complete)return false;
        bool note=pencil&&digit!=0;
        if(note?Values[i]!=0:Values[i]==digit&&Notes[i]==0)return false;
        history.Push(new Change{Index=i,Previous=Values[i],Notes=(int[])Notes.Clone()});
        Started=true;
        if(note){Notes[i]^=1<<digit;return true;}
        Values[i]=digit;Notes[i]=0;
        if(digit!=0)
            for(int j=0;j<81;j++)if(Related(i,j))Notes[j]&=~(1<<digit);
        return true;
    }
    public void Undo(){
        if(!CanUndo)return;
        var move=history.Pop();Selected=move.Index;
        Values[Selected]=move.Previous;Array.Copy(move.Notes,Notes,81);
    }
    int Candidates(int i){
        int mask=0x3fe;
        for(int j=0;j<81;j++)if(Related(i,j))mask&=~(1<<Values[j]);
        return mask;
    }
    string Explain(int i,int[] masks){
        int bit=1<<Solution[i];
        if(masks[i]==bit)return "排除同行、同列和同宫的数字后，只剩 "+Solution[i];
        bool row=true,col=true,box=true;
        for(int j=0;j<81;j++)if(j!=i&&(masks[j]&bit)!=0){
            if(j/9==i/9)row=false;
            if(j%9==i%9)col=false;
            if(BoxOf(j)==BoxOf(i))box=false;
        }
        return row||col||box?(row?"这一行":col?"这一列":"这个宫")+"只有此格可以填 "+Solution[i]:null;
    }
    public string Hint(){
        if(Complete)return null;
        // Resolve incorrect entries before explaining deductions from the board.
        int target=-1;
        for(int k=0;k<81;k++){
            int i=(Selected+k)%81;
            if(Wrong(i)){target=i;break;}
        }
        string reason=null;
        if(target>=0)reason="这一格填错了，已改为 "+Solution[target];
        else{
            int[] masks=new int[81];
            for(int i=0;i<81;i++)if(Values[i]==0)masks[i]=Candidates(i);
            for(int k=0;k<81;k++){
                int i=(Selected+k)%81;
                if(Values[i]!=0)continue;
                if(target<0)target=i;
                reason=Explain(i,masks);
                if(reason!=null){target=i;break;}
            }
            if(reason==null)reason="已为你填入 "+Solution[target];
        }
        Selected=target;Enter(Solution[target],false);Hints++;
        return "第 "+(target/9+1)+" 行第 "+(target%9+1)+" 列  ·  "+reason;
    }
    const int Magic=0x53444b31;
    public void Save(string file,long ms){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string temp=file+".new";
        using(var w=new BinaryWriter(File.Create(temp))){
            w.Write(Magic);w.Write(Level);w.Write(ms);w.Write(Selected);w.Write(Hints);w.Write(Started);
            for(int i=0;i<81;i++){
                w.Write((byte)Given[i]);w.Write((byte)Values[i]);w.Write((ushort)Notes[i]);
            }
        }
        if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
    }
    public static SudokuGame Load(string file,out long ms){
        using(var r=new BinaryReader(File.OpenRead(file))){
            if(r.ReadInt32()!=Magic)throw new InvalidDataException();
            int level=r.ReadInt32();ms=r.ReadInt64();
            int selected=r.ReadInt32(),hints=r.ReadInt32();bool started=r.ReadBoolean();
            if(level<0||level>2||ms<0||ms>315360000000L||selected<0||selected>=81||hints<0)
                throw new InvalidDataException();
            int[] given=new int[81],values=new int[81],notes=new int[81];
            int clues=0;
            for(int i=0;i<81;i++){
                int g=given[i]=r.ReadByte(),v=values[i]=r.ReadByte(),n=notes[i]=r.ReadUInt16();
                if(g>9||v>9||g!=0&&g!=v||(n&~0x3fe)!=0||n!=0&&v!=0)throw new InvalidDataException();
                if(g!=0)clues++;
            }
            if(r.BaseStream.Position!=r.BaseStream.Length||clues<25||clues>45)throw new InvalidDataException();
            int[] solution=SudokuPuzzle.SolveUnique(given);
            if(solution==null)throw new InvalidDataException();
            var game=new SudokuGame(level,given,solution){Selected=selected,Hints=hints,Started=started};
            Array.Copy(values,game.Values,81);Array.Copy(notes,game.Notes,81);
            return game;
        }
    }
}
