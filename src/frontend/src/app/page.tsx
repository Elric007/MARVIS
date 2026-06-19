'use client';

import React, { useState } from 'react';
import Sidebar from '@/components/Sidebar';
import ChatTab from '@/components/ChatTab';
import KnowledgeTab from '@/components/KnowledgeTab';
import DashboardTab from '@/components/DashboardTab';

export default function Home() {
  const [activeTab, setActiveTab] = useState('chat');
  const [userRole, setUserRole] = useState('Employee');

  return (
    <main className="flex h-screen w-screen overflow-hidden bg-[#070b12] text-slate-300 font-sans">
      <Sidebar
        activeTab={activeTab}
        setActiveTab={setActiveTab}
        userRole={userRole}
        setUserRole={setUserRole}
      />

      <div className="flex-1 flex flex-col overflow-hidden h-full">
        {activeTab === 'chat' && <ChatTab userRole={userRole} />}
        {activeTab === 'knowledge' && <KnowledgeTab />}
        {activeTab === 'dashboard' && userRole === 'Admin' && <DashboardTab />}
      </div>
    </main>
  );
}
