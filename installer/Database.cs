// Native Windows Installer authoring API. The only custom code runs at build time.
using System;
using System.Runtime.InteropServices;

public static class PackageDb {
    const string Msi = "msi.dll";
    [DllImport(Msi, CharSet=CharSet.Unicode)] static extern uint MsiOpenDatabase(string file, IntPtr mode, out uint db);
    [DllImport(Msi, CharSet=CharSet.Unicode)] static extern uint MsiDatabaseImport(uint db,string dir,string table);
    [DllImport(Msi, CharSet=CharSet.Unicode)] static extern uint MsiDatabaseOpenView(uint db,string sql,out uint view);
    [DllImport(Msi)] static extern uint MsiCreateRecord(uint fields);
    [DllImport(Msi, CharSet=CharSet.Unicode)] static extern uint MsiRecordSetStream(uint rec,uint field,string file);
    [DllImport(Msi)] static extern uint MsiViewExecute(uint view,uint rec);
    [DllImport(Msi, CharSet=CharSet.Unicode)] static extern uint MsiGetSummaryInformation(uint db,string path,uint count,out uint info);
    [DllImport(Msi, CharSet=CharSet.Unicode)] static extern uint MsiSummaryInfoSetProperty(uint info,uint prop,uint type,int number,IntPtr time,string value);
    [DllImport(Msi)] static extern uint MsiSummaryInfoPersist(uint info);
    [DllImport(Msi)] static extern uint MsiDatabaseCommit(uint db);
    [DllImport(Msi)] static extern uint MsiCloseHandle(uint handle);
    static void Check(uint code, string what) {
        if(code!=0) throw new Exception(what+" ("+code+")");
    }
    static void Stream(uint db,string sql,string file){
        uint view=0,rec=MsiCreateRecord(1);
        try {
            Check(MsiDatabaseOpenView(db,sql,out view),sql);
            Check(MsiRecordSetStream(rec,1,file),file);
            Check(MsiViewExecute(view,rec),sql);
        } finally {MsiCloseHandle(view); MsiCloseHandle(rec);}
    }
    static void Text(uint summary,uint prop,string value){
        Check(MsiSummaryInfoSetProperty(summary,prop,30,0,IntPtr.Zero,value),value);
    }
    public static void Create(string dir,string target,string[] tables,string cab,string icon){
        uint db=0,summary=0;
        try {
            Check(MsiOpenDatabase(target,new IntPtr(3),out db),"open");
            foreach(string t in tables)Check(MsiDatabaseImport(db,dir,t+".idt"),t);
            Stream(db,"INSERT INTO _Streams (Name, Data) VALUES ('payload.cab', ?)",cab);
            Stream(db,"INSERT INTO Icon (Name, Data) VALUES ('door.ico', ?)",icon);
            Check(MsiGetSummaryInformation(db,null,16,out summary),"summary");
            Check(MsiSummaryInfoSetProperty(summary,1,2,936,IntPtr.Zero,null),"encoding");
            Text(summary,2,"Installation Database");
            Text(summary,3,"Richard的门");
            Text(summary,4,"RichardLin-Lab");
            Text(summary,7,"x64;2052");
            Text(summary,9,Guid.NewGuid().ToString("B").ToUpperInvariant());
            Check(MsiSummaryInfoSetProperty(summary,14,3,500,IntPtr.Zero,null),"version");
            Check(MsiSummaryInfoSetProperty(summary,15,3,10,IntPtr.Zero,null),"flags");
            Check(MsiSummaryInfoPersist(summary),"persist");
            Check(MsiDatabaseCommit(db),"commit");
        } finally {MsiCloseHandle(summary);MsiCloseHandle(db);}
    }
}