# toglie dal pacchetto cio che NYX Wave non usa; uso: alleggerisci_pacchetto.py cartella/.rockbox (iPod mini 1G)
import os,sys,shutil
D=sys.argv[1]; assert D.endswith('.rockbox') and os.path.isfile(D+'/viewers.config')
def size(): return sum(os.path.getsize(os.path.join(a,f)) for a,_,fs in os.walk(D) for f in fs), sum(len(fs) for _,_,fs in os.walk(D))
def rm(p):
    q=os.path.join(D,p)
    if os.path.isdir(q): shutil.rmtree(q)
    elif os.path.exists(q): os.remove(q)
    else: print('non presente:',p)
def keep(d,names):
    miss=set(names)-set(os.listdir(D+'/'+d)); assert not miss,miss
    for x in os.listdir(D+'/'+d):
        if x not in names: rm(d+'/'+x)
a=size()
keep('codecs',[x+'.codec' for x in 'aac aac_bsf alac mpa flac wav wav64 aiff vorbis opus wma wmapro ape wavpack'.split()])
keep('langs',['italiano.lng','english.lng'])
for p in 'debug eqs rocks/apps/eq_optimizer.rock backdrops/cabbiev2.bmp rocks/games rocks/demos/lua_scripts rocks/viewers/lua rocks/tagcache.rock rocks/apps/main_menu_config.rock rocks/apps/tagnavi_edit.rock rocks/apps/lrcplayer.rock rocks/apps/lastfm_scrobbler.rock rocks/apps/disktidy.config rocks/viewers/lastfm_scrobbler_viewer.rock rocks/viewers/theme_remove.rock wps/cabbiev2 wps/cabbiev2.wps wps/cabbiev2.fms wps/classic_statusbar wps/classic_statusbar.sbs themes/cabbiev2.cfg themes/rockbox_default_icons.cfg themes/rockbox_failsafe.cfg fonts/05-Cabbie-Bold.fnt fonts/12-Adobe-Helvetica.fnt docs/sample.icons docs/sample.colours'.split(): rm(p)
v=D+'/viewers.config'; L=open(v).read().splitlines(); L=[l for l in L if l and not any(k in l for k in ('lrcplayer','lastfm','theme_remove'))]; open(v,'w').write('\n'.join(L)+'\n')
for l in L: assert os.path.isfile(D+'/rocks/'+l.split(',')[1]+'.rock'),l
b=size(); print('pacchetto: %d file %.1f MB -> %d file %.1f MB'%(a[1],a[0]/1e6,b[1],b[0]/1e6)); print('temi:',os.listdir(D+'/themes'))
