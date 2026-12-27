using UnityEngine;

namespace SundayServiceKart
{
    // Where we are, what to look out for and what to try, while the lights
    // count down.
    sealed partial class RaceHUD
    {
        public SimDares Dares;
        // The dares done before today.
        public int DaresWon;
        public int Engine;
        const float DareSeconds=9;

        void CourseCard(SimRace sim,Rect pane,float s)
        {
            float age=sim.Time+3,left=-.55f-sim.Time;
            if(age<.35f || left<=0)return;
            float into=1-Mathf.Pow(1-Mathf.Clamp01((age-.35f)*3.2f),3),away=Mathf.Pow(Mathf.Clamp01(1-left*5),2);
            var course=roster.Courses[sim.Track.Id];
            bool farm=SimRace.Farmland(sim.Track.Id),city=SimRace.BigCity(sim.Track.Id);
            float w=640*s,h=(farm||city?142:104)*s,x=pane.center.x,y=pane.yMax-(120*s+h)+(1-into+away)*330*s;
            // Never into the view below.
            GUI.BeginGroup(pane);
            x-=pane.x;y-=pane.y;
            Tag(x-w/2-10*s,y+9*s,w+20*s,h,RGB(0xb65a06));
            Tag(x-w/2,y,w,h,Ink);
            GUI.EndGroup();
            x+=pane.x;y+=pane.y;
            if(y+h*.5f>pane.yMax)return;
            Label(race,course.Name,x-20*s,y+40*s,58*s,Gold,0,470*s);
            Label(condensed,captions.Shortcut.Show(Engine,CupLine(course.Cup),"cc"),x-26*s,y+81*s,28*s,Mint,0,450*s);
            if(farm||city)
                Label(condensed,farm?"Hens, guineas and deer cross the road!":"Mind the window washers!",x-34*s,y+114*s,27*s,White,0,460*s);
        }

        int cupShown=-1;
        string cupLine;
        string CupLine(int cup)
        {
            if(cup!=cupShown){cupShown=cup;cupLine=roster.Cups[cup].Name+"  /  ";}
            return cupLine;
        }

        // Listed at the start. Afterwards each one shows itself when it is done.
        void DareList(SimRace sim,Rect pane,float x,float y,float s)
        {
            if(Dares==null)return;
            float age=sim.Time+2.4f;
            float shown=Mathf.Clamp01(age*3)*Mathf.Clamp01((DareSeconds-sim.Time)*3);
            shown=shown*shown*(3-2*shown);
            int row=0;
            // In from the edge of the screen. A view with a neighbour on that
            // side has no edge to come from.
            bool edge=pane.x<1;
            if(shown>(edge?0:.5f))
            {
                float dx=x-(edge?(1-shown)*420*s:0);
                Box(dx,y,346*s,30*s,Navy,12*s);
                Label(block,"DARES",dx+60*s,y+15*s,17*s,Gold);
                y+=34*s;
                for(int n=0;n<SimDares.PerCourse;n++,row++)Line(n,dx,y+row*38*s,sim.Time-Dares.DoneAt[n]);
                return;
            }
            for(int n=0;n<SimDares.PerCourse;n++)
            {
                float since=sim.Time-Dares.DoneAt[n];
                if(since<0 || since>3.6f)continue;
                float slide=Mathf.Clamp01(since*4)*Mathf.Clamp01((3.6f-since)*4);
                slide=slide*slide*(3-2*slide);
                if(edge || slide>.5f)Line(n,x-(edge?(1-slide)*420*s:0),y+row++*38*s,since);
            }

            void Line(int n,float left,float top,float since)
            {
                bool done=(Dares.Done&(1<<n))!=0,old=(DaresWon&(1<<n))!=0;
                float flash=done && since>=0 && since<.7f?1-since/.7f:0;
                Box(left,top,346*s,34*s,Color.Lerp(Ink,Gold,flash),12*s);
                Star(done?2:old?2:0,left+20*s,top+17*s,(26+16*flash)*s);
                string progress=Dares.Progress(n);
                float room=(progress==null?296:228)*s;
                Label(condensed,SimDares.Text(sim.Track.Id,n),left+40*s+room/2,top+17*s,24*s,done?Mint:White,0,room);
                if(progress!=null)Label(block,progress,left+306*s,top+17*s,15*s,Gold,0,66*s);
            }
        }
    }
}
