import React from 'react';
import { MessageSquare, Database, BarChart3, Shield, User, Users } from 'lucide-react';

interface SidebarProps {
  activeTab: string;
  setActiveTab: (tab: string) => void;
  userRole: string;
  setUserRole: (role: string) => void;
}

export default function Sidebar({ activeTab, setActiveTab, userRole, setUserRole }: SidebarProps) {
  const menuItems = [
    { id: 'chat', label: 'AI Assistant', icon: MessageSquare },
    { id: 'knowledge', label: 'Knowledge Base', icon: Database },
    { id: 'dashboard', label: 'Admin Metrics', icon: BarChart3, adminOnly: true },
  ];

  return (
    <div className="w-64 glass border-r flex flex-col justify-between h-screen p-4 text-slate-300">
      <div>
        <div className="flex items-center gap-3 mb-8 px-2">
          <div className="h-9 w-9 rounded-lg bg-indigo-600 flex items-center justify-center font-bold text-white shadow-lg shadow-indigo-500/30">
            M
          </div>
          <div>
            <h1 className="font-semibold text-white tracking-wider text-sm">MARVIS AI</h1>
            <span className="text-[10px] text-indigo-400 font-medium block">Enterprise Assistant</span>
          </div>
        </div>

        <nav className="space-y-1.5">
          {menuItems.map((item) => {
            if (item.adminOnly && userRole !== 'Admin') return null;
            const Icon = item.icon;
            const isActive = activeTab === item.id;
            return (
              <button
                key={item.id}
                onClick={() => setActiveTab(item.id)}
                className={`w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-all duration-200 ${
                  isActive
                    ? 'bg-indigo-600/15 text-indigo-400 border border-indigo-500/20'
                    : 'hover:bg-slate-800/50 hover:text-white'
                }`}
              >
                <Icon size={18} className={isActive ? 'text-indigo-400' : 'text-slate-400'} />
                {item.label}
              </button>
            );
          })}
        </nav>
      </div>

      <div className="border-t border-slate-800/80 pt-4 space-y-3">
        <div className="px-2">
          <span className="text-xs text-slate-500 uppercase tracking-wider block mb-2">Configure Mock Claims</span>
          <div className="grid grid-cols-3 gap-1 p-0.5 bg-slate-950/60 border border-slate-800 rounded-lg">
            {['Employee', 'Manager', 'Admin'].map((role) => {
              const isSelected = userRole === role;
              return (
                <button
                  key={role}
                  onClick={() => {
                    setUserRole(role);
                    if (role !== 'Admin' && activeTab === 'dashboard') {
                      setActiveTab('chat');
                    }
                  }}
                  className={`text-[10px] font-semibold py-1 rounded transition-all ${
                    isSelected
                      ? 'bg-indigo-600 text-white shadow-sm'
                      : 'text-slate-400 hover:text-white hover:bg-slate-900'
                  }`}
                >
                  {role[0]}
                </button>
              );
            })}
          </div>
        </div>

        <div className="flex items-center gap-3 px-2 py-1.5 rounded-lg bg-slate-900/40 border border-slate-800/30">
          <div className="h-8 w-8 rounded-full bg-indigo-500/10 flex items-center justify-center border border-indigo-500/20 text-indigo-400">
            <User size={16} />
          </div>
          <div className="truncate">
            <div className="text-xs font-semibold text-white truncate">
              {userRole === 'Admin' ? 'System Admin' : userRole === 'Manager' ? 'Team Manager' : 'Regular Employee'}
            </div>
            <div className="text-[10px] text-slate-500 font-medium truncate">{userRole.toLowerCase()}@marvis.ai</div>
          </div>
        </div>
      </div>
    </div>
  );
}
